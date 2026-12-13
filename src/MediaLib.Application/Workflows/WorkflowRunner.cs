namespace MediaLib.Application.Workflows;

using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Text.Json;
using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Domain.Workflows;

public sealed class WorkflowRunner : IWorkflowRunner, IDisposable
{
    private static readonly Meter Metre = new("MediaLib.Workflows");
    private static readonly Counter<long> RunsDemarres =
        Metre.CreateCounter<long>("medialib.workflows.runs.demarres");
    private static readonly Counter<long> RunsReussis =
        Metre.CreateCounter<long>("medialib.workflows.runs.reussis");
    private static readonly Counter<long> RunsEchoues =
        Metre.CreateCounter<long>("medialib.workflows.runs.echoues");
    private static readonly Histogram<double> DureeRuns =
        Metre.CreateHistogram<double>("medialib.workflows.runs.duree", unit: "ms");

    public void Dispose() => Metre.Dispose();

    private static readonly JsonSerializerOptions OptionsJson = new(JsonSerializerDefaults.Web);

    private readonly IWorkflowStore _definitions;
    private readonly IWorkflowRunStore _runs;
    private readonly IWorkflowApprovalStore _approbations;
    private readonly IWorkflowValidator _validateur;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public WorkflowRunner(
        IWorkflowStore definitions,
        IWorkflowRunStore runs,
        IWorkflowApprovalStore approbations,
        IWorkflowValidator validateur,
        IUnitOfWork uow,
        IClock clock)
    {
        _definitions = definitions;
        _runs = runs;
        _approbations = approbations;
        _validateur = validateur;
        _uow = uow;
        _clock = clock;
    }

    public async Task<Resultat> TraiterMessageAsync(OutboxMessage message, CancellationToken ct = default)
    {
        var definitions = await _definitions
            .ListerAsync(ct)
            .ConfigureAwait(false);
        var cibles = definitions
            .Where(definition =>
                definition.Statut == StatutDefinitionWorkflow.Active
                && string.Equals(definition.Declencheur, message.Type, StringComparison.Ordinal))
            .ToList();

        if (cibles.Count == 0)
        {
            return Resultat.Succes();
        }

        foreach (var definition in cibles)
        {
            var correlationId = $"{message.Type}:{message.AggregateId}";
            if (await _runs.CorrelationIdExisteAsync(correlationId, ct).ConfigureAwait(false))
            {
                continue; // Idempotence : un run existe déjà pour cet événement.
            }

            var run = WorkflowRun.Demarrer(
                definition.Id,
                message.Type,
                message.PayloadJson,
                correlationId,
                _clock.UtcNow);
            RunsDemarres.Add(1);
            await _runs.AjouterAsync(run, ct).ConfigureAwait(false);
            await ExecuterDepuisEtapeAsync(run, definition, "start", ct).ConfigureAwait(false);
        }

        return Resultat.Succes();
    }

    public async Task ReprendreRunsEchusAsync(CancellationToken ct = default)
    {
        var maintenant = _clock.UtcNow;
        var approbationsEnAttente = await _approbations.EnAttenteAsync(ct).ConfigureAwait(false);
        foreach (var approbation in approbationsEnAttente.Where(a => a.EstExpirée(maintenant)))
        {
            approbation.Expirer(maintenant);
            await _approbations.EnregistrerAsync(approbation, ct).ConfigureAwait(false);
            var runLié = await _runs.TrouverParIdAsync(approbation.WorkflowRunId, ct).ConfigureAwait(false);
            if (runLié is { Statut: StatutRunWorkflow.EnAttenteApprobation })
            {
                runLié.Echouer(
                    $"Approbation expirée à l'étape {approbation.EtapeId}.",
                    maintenant);
                RunsEchoues.Add(1);
                await _runs.EnregistrerAsync(runLié, ct).ConfigureAwait(false);
            }
        }

        var runsEchus = await _runs.RunsAReprendreAsync(maintenant, ct).ConfigureAwait(false);
        foreach (var run in runsEchus)
        {
            var definition = await _definitions
                .TrouverParIdAsync(run.WorkflowDefinitionId, ct)
                .ConfigureAwait(false);
            if (definition is null || definition.Statut != StatutDefinitionWorkflow.Active)
            {
                continue;
            }

            run.ReprendreApresCrash(maintenant);
            await _runs.EnregistrerAsync(run, ct).ConfigureAwait(false);
            await ExecuterDepuisEtapeAsync(run, definition, run.EtapeCourante, ct).ConfigureAwait(false);
        }
    }

    public async Task<Resultat> ReprendreApresApprobationAsync(Guid runId, CancellationToken ct = default)
    {
        var run = await _runs.TrouverParIdAsync(runId, ct).ConfigureAwait(false);
        if (run is null)
        {
            return Resultat.Echec(ErreursMetier.WorkflowRunIntrouvable);
        }

        if (run.Statut != StatutRunWorkflow.EnAttenteApprobation)
        {
            return Resultat.Echec(ErreursMetier.WorkflowRunDejaTermine);
        }

        var definition = await _definitions
            .TrouverParIdAsync(run.WorkflowDefinitionId, ct)
            .ConfigureAwait(false);
        if (definition is null)
        {
            return Resultat.Echec(ErreursMetier.WorkflowIntrouvable);
        }

        run.Reprendre(_clock.UtcNow);
        await _runs.EnregistrerAsync(run, ct).ConfigureAwait(false);
        await ExecuterDepuisEtapeAsync(run, definition, run.EtapeCourante, ct).ConfigureAwait(false);
        return Resultat.Succes();
    }

    private async Task<Resultat> ExecuterDepuisEtapeAsync(
        WorkflowRun run,
        WorkflowDefinition definition,
        string etapeId,
        CancellationToken ct)
    {
        var validation = _validateur.Valider(definition.GrapheJson);
        if (!validation.EstSucces)
        {
            run.Echouer(validation.Erreur!.Detail, _clock.UtcNow);
            RunsEchoues.Add(1);
            await _runs.EnregistrerAsync(run, ct).ConfigureAwait(false);
            return Resultat.Echec(validation.Erreur!);
        }

        var graphe = validation.Valeur!;
        var debut = DateTimeOffset.UtcNow;
        var noeudCourant = graphe.Noeud(etapeId) ?? graphe.Noeud("start");
        var gardeFou = 0;

        while (noeudCourant is not null)
        {
            if (++gardeFou > 100)
            {
                run.Echouer("Boucle d'exécution détectée (garde-fou).", _clock.UtcNow);
                RunsEchoues.Add(1);
                await _runs.EnregistrerAsync(run, ct).ConfigureAwait(false);
                return Resultat.Echec(ErreursMetier.WorkflowGrapheInvalide);
            }

            run.AtteindreEtape(noeudCourant.Id, _clock.UtcNow);

            switch (noeudCourant.Type)
            {
                case TypesNoeudsWorkflow.Demarrage:
                case TypesNoeudsWorkflow.Fin:
                    run.Reussir(_clock.UtcNow);
                    DureeRuns.Record((DateTimeOffset.UtcNow - debut).TotalMilliseconds);
                    RunsReussis.Add(1);
                    await _runs.EnregistrerAsync(run, ct).ConfigureAwait(false);
                    return Resultat.Succes();

                case TypesNoeudsWorkflow.Audit:
                    await _uow.JournalAudit.AjouterAsync(
                        new JournalAudit(
                            0,
                            null,
                            $"workflow:{definition.Cle}",
                            "WorkflowRun",
                            run.Id.ToString(),
                            $"etape={noeudCourant.Id}",
                            _clock.UtcNow,
                            null),
                        ct).ConfigureAwait(false);
                    break;

                case TypesNoeudsWorkflow.Notification:
                    await NotifierAsync(run, noeudCourant, definition, ct).ConfigureAwait(false);
                    break;

                case TypesNoeudsWorkflow.Delai:
                    var secondes = int.TryParse(
                        noeudCourant.Parametres.GetValueOrDefault("secondes"), out var valeur)
                        && valeur is > 0 and <= 86_400
                            ? valeur
                            : 60;
                    run.PlanifierReprise(_clock.UtcNow.AddSeconds(secondes), _clock.UtcNow);
                    await _runs.EnregistrerAsync(run, ct).ConfigureAwait(false);
                    return Resultat.Succes();

                case TypesNoeudsWorkflow.Approbation:
                    var role = noeudCourant.Parametres.GetValueOrDefault("roleApprobateur", "Admin");
                    await _approbations.AjouterAsync(
                        WorkflowApproval.Creer(run.Id, noeudCourant.Id, role, _clock.UtcNow),
                        ct).ConfigureAwait(false);
                    run.MettreEnAttenteApprobation(_clock.UtcNow);
                    await _runs.EnregistrerAsync(run, ct).ConfigureAwait(false);
                    return Resultat.Succes();

                case TypesNoeudsWorkflow.Condition:
                    var etat = EvaluerCondition(noeudCourant, run.PayloadJson);
                    noeudCourant = SuivreCondition(graphe, noeudCourant, etat);
                    continue;
            }

            var sortants = graphe.LiensSortants(noeudCourant.Id);
            var suivant = sortants.Count > 0 ? sortants[0] : null;
            if (suivant is null)
            {
                // Pas de lien sortant sur un nœud non terminal : fin de fait.
                run.Reussir(_clock.UtcNow);
                DureeRuns.Record((DateTimeOffset.UtcNow - debut).TotalMilliseconds);
                RunsReussis.Add(1);
                await _runs.EnregistrerAsync(run, ct).ConfigureAwait(false);
                return Resultat.Succes();
            }

            noeudCourant = graphe.Noeud(suivant.Vers);
        }

        return Resultat.Succes();
    }

    private async Task NotifierAsync(
        WorkflowRun run,
        NoeudWorkflow noeud,
        WorkflowDefinition definition,
        CancellationToken ct)
    {
        var cible = noeud.Parametres.GetValueOrDefault("utilisateurId");
        if (string.IsNullOrWhiteSpace(cible))
        {
            // Cible par défaut : le membre à l'origine du déclencheur, si présent dans le payload.
            cible = LireChampPayload(run.PayloadJson, "utilisateurId");
        }

        if (string.IsNullOrWhiteSpace(cible))
        {
            return;
        }

        await _uow.Notifications.AjouterAsync(
            Notification.Creer(
                cible,
                TypeNotification.Systeme,
                noeud.Parametres.GetValueOrDefault("titre", $"Workflow {definition.Nom}"),
                noeud.Parametres.GetValueOrDefault("message", "Une étape de workflow s'est exécutée."),
                null,
                _clock.UtcNow),
            ct).ConfigureAwait(false);
    }

    private static bool EvaluerCondition(NoeudWorkflow noeud, string payloadJson)
    {
        var champ = noeud.Parametres.GetValueOrDefault("champ");
        var valeurAttendue = noeud.Parametres.GetValueOrDefault("valeur");
        if (string.IsNullOrWhiteSpace(champ))
        {
            return false;
        }

        return string.Equals(
            LireChampPayload(payloadJson, champ),
            valeurAttendue,
            StringComparison.OrdinalIgnoreCase);
    }

    private static NoeudWorkflow? SuivreCondition(
        WorkflowGraphe graphe,
        NoeudWorkflow noeud,
        bool etat)
    {
        var etiquette = etat ? "vrai" : "faux";
        var sortants = graphe.LiensSortants(noeud.Id);
        LienWorkflow? lien = null;
        foreach (var item in sortants)
        {
            if (string.Equals(item.Etiquette, etiquette, StringComparison.OrdinalIgnoreCase))
            {
                lien = item;
                break;
            }
        }

        lien ??= sortants.Count > 0 ? sortants[0] : null;
        return lien is null ? null : graphe.Noeud(lien.Vers);
    }

    private static string? LireChampPayload(string payloadJson, string champ)
    {
        try
        {
            using var document = JsonDocument.Parse(payloadJson);
            return document.RootElement.TryGetProperty(champ, out var propriete)
                && propriete.ValueKind == JsonValueKind.String
                    ? propriete.GetString()
                    : propriete.ValueKind is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False
                        ? propriete.GetRawText()
                        : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
