namespace MediaLib.Api.Features.Workflows;

using MediaLib.Api.Infrastructure;
using MediaLib.Application.Workflows;
using MediaLib.Domain;
using MediaLib.Domain.Workflows;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

/// <summary>
/// Administration des workflows (Admin) : CRUD validé, activation, exécution
/// manuelle, exécutions et approbations. Liste blanche d'actions ; toutes les
/// mutations passent par le proxy BFF (anti-CSRF) et l'audit middleware.
/// </summary>
public static class WorkflowAdminEndpoints
{
    public static IEndpointRouteBuilder MapWorkflowAdminEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/admin/workflows")
            .WithTags("Workflows")
            .RequireAuthorization(Politiques.EstAdmin);

        groupe.MapGet("", async (
                IWorkflowAdminService service,
                CancellationToken ct) =>
            {
                var resultat = await service.ListerAsync(ct).ConfigureAwait(false);
                return TypedResults.Ok(resultat.Valeur!);
            })
            .WithName("ListerWorkflows")
            .WithSummary("Liste des workflows (Admin)")
            .Produces<List<WorkflowDefinition>>(StatusCodes.Status200OK);

        groupe.MapPost("", async (
                WorkflowDefinitionRequest demande,
                IWorkflowAdminService service,
                System.Security.Claims.ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var createurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(createurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service.CreerAsync(
                    demande.Cle, demande.Nom, demande.Description,
                    demande.Declencheur, demande.GrapheJson, createurId, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Created($"/api/admin/workflows/{resultat.Valeur!.Id}", resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("CreerWorkflow")
            .WithSummary("Créer un workflow (graphe JSON validé — Admin)")
            .Produces<WorkflowDefinition>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapPut("/{id:guid}", async (
                Guid id,
                WorkflowDefinitionRequest demande,
                IWorkflowAdminService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.ModifierAsync(
                    id, demande.Nom, demande.Description,
                    demande.Declencheur, demande.GrapheJson, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("ModifierWorkflow")
            .WithSummary("Modifier un workflow non actif (Admin)")
            .Produces<WorkflowDefinition>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapPost("/{id:guid}/activer", async (
                Guid id,
                IWorkflowAdminService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.ActiverAsync(id, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("ActiverWorkflow")
            .WithSummary("Activer un workflow (revalide le graphe — Admin)")
            .Produces<WorkflowDefinition>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapPost("/{id:guid}/desactiver", async (
                Guid id,
                IWorkflowAdminService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.DesactiverAsync(id, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("DesactiverWorkflow")
            .WithSummary("Désactiver un workflow (Admin)")
            .Produces<WorkflowDefinition>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapPost("/{id:guid}/executer", async (
                Guid id,
                WorkflowExecutionRequest demande,
                IWorkflowAdminService service,
                System.Security.Claims.ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var createurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(createurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service.ExecuterManuellementAsync(
                    id, demande.PayloadJson, createurId, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Accepted($"/api/admin/workflows/{id}/runs")
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("ExecuterWorkflow")
            .WithSummary("Déclencher manuellement un workflow actif (Admin)")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapGet("/runs", async (
                Guid? workflowId,
                IWorkflowRunStore store,
                CancellationToken ct) =>
                TypedResults.Ok(await store.ListerAsync(workflowId, ct).ConfigureAwait(false)))
            .WithName("ListerWorkflowRuns")
            .WithSummary("Exécutions récentes (Admin)")
            .Produces<List<WorkflowRun>>(StatusCodes.Status200OK);

        groupe.MapGet("/approbations", async (
                IWorkflowApprovalStore store,
                CancellationToken ct) =>
                TypedResults.Ok(await store.EnAttenteAsync(ct).ConfigureAwait(false)))
            .WithName("ApprobationsEnAttente")
            .WithSummary("Demandes d'approbation en attente (Admin)")
            .Produces<List<WorkflowApproval>>(StatusCodes.Status200OK);

        groupe.MapPost("/runs/{runId:guid}/approbations/{approbationId:guid}/decision", async (
                Guid runId,
                Guid approbationId,
                WorkflowDecisionRequest demande,
                IWorkflowRunner runner,
                IWorkflowApprovalStore approbations,
                IWorkflowRunStore runs,
                System.Security.Claims.ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var decideurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(decideurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var approbation = await approbations.TrouverParIdAsync(approbationId, ct).ConfigureAwait(false);
                if (approbation is null || approbation.WorkflowRunId != runId)
                {
                    return ErreursMetier.WorkflowApprobationIntrouvable.Problem(context);
                }

                var decision = approbation.Decider(
                    demande.Approuvee, decideurId, demande.Commentaire, DateTime.UtcNow);
                if (!decision.EstSucces)
                {
                    return decision.Erreur!.Problem(context);
                }

                await approbations.EnregistrerAsync(approbation, ct).ConfigureAwait(false);
                if (demande.Approuvee)
                {
                    var reprise = await runner.ReprendreApresApprobationAsync(runId, ct).ConfigureAwait(false);
                    if (!reprise.EstSucces)
                    {
                        return reprise.Erreur!.Problem(context);
                    }
                }
                else
                {
                    var run = await runs.TrouverParIdAsync(runId, ct).ConfigureAwait(false);
                    if (run is not null)
                    {
                        run.Echouer(
                            $"Workflow refusé à l'étape {approbation.EtapeId} par {decideurId}.",
                            DateTime.UtcNow);
                        await runs.EnregistrerAsync(run, ct).ConfigureAwait(false);
                    }
                }

                return TypedResults.NoContent();
            })
            .WithName("DeciderApprobation")
            .WithSummary("Approuver ou refuser une étape (Admin)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
