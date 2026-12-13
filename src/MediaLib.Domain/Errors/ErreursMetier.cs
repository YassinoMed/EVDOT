namespace MediaLib.Domain;

/// <summary>Erreurs métier typées, traduites en ProblemDetails à la frontière HTTP.</summary>
public sealed record ErreurMetier(string Code, string Titre, string Detail, int StatutHttp = 400)
{
    public static readonly ErreurMetier IsbnRequis = new("isbn-requis", "ISBN requis", "L'ISBN est obligatoire.");
    public static readonly ErreurMetier IsbnFormatInvalide = new("isbn-invalide", "ISBN invalide", "L'ISBN doit contenir 10 ou 13 caractères valides.");

    public static readonly ErreurMetier ParametreInvalide = new("parametre-invalide", "Paramètre invalide", "Un paramètre de requête est invalide.", 400);

    public static readonly ErreurMetier PlusDExemplairesDisponibles = new(
        "indisponible", "Exemplaire indisponible",
        "Aucun exemplaire n'est actuellement disponible pour ce livre.", 409);

    public static readonly ErreurMetier LimiteEmpruntsAtteinte = new(
        "limite-emprunts", "Limite d'emprunts atteinte",
        "Vous ne pouvez pas avoir plus de 5 emprunts en cours simultanément.", 409);

    public static readonly ErreurMetier DejaRendu = new(
        "deja-rendu", "Emprunt déjà retourné", "Cet emprunt a déjà fait l'objet d'un retour.", 409);

    public static readonly ErreurMetier IsbnDejaUtilise = new(
        "isbn-duplique", "ISBN déjà utilisé", "Un livre avec cet ISBN existe déjà.", 409);

    public static readonly ErreurMetier LivreIntrouvable = new(
        "livre-introuvable", "Livre introuvable", "Le livre demandé n'existe pas.", 404);

    public static readonly ErreurMetier AuteurIntrouvable = new(
        "auteur-introuvable", "Auteur introuvable", "L'auteur demandé n'existe pas.", 404);

    public static readonly ErreurMetier CategorieIntrouvable = new(
        "categorie-introuvable", "Catégorie introuvable", "La catégorie demandée n'existe pas.", 404);

    public static readonly ErreurMetier StockIncoherent = new(
        "stock-incoherent", "Stock incohérent", "Le nombre d'exemplaires demandés est incohérent.", 409);

    public static readonly ErreurMetier ElementLie = new(
        "element-lie", "Élément lié", "Cet élément ne peut pas être supprimé car des livres y sont associés.", 409);

    public static readonly ErreurMetier LivreLie = new(
        "livre-lie", "Livre lié", "Ce livre ne peut pas être supprimé car des emprunts y sont associés.", 409);

    public static readonly ErreurMetier EmpruntIntrouvable = new(
        "emprunt-introuvable", "Emprunt introuvable", "L'emprunt demandé n'existe pas.", 404);

    public static readonly ErreurMetier UtilisateurIntrouvable = new(
        "utilisateur-introuvable", "Utilisateur introuvable", "L'utilisateur demandé n'existe pas.", 404);

    public static readonly ErreurMetier IdentifiantsInvalides = new(
        "identifiants-invalides", "Identifiants invalides", "E-mail ou mot de passe incorrect.", 401);

    public static readonly ErreurMetier NonAuthentifie = new(
        "non-authentifie", "Non authentifié", "Un jeton d'accès valide est requis.", 401);

    public static readonly ErreurMetier AccesInterdit = new(
        "acces-interdit", "Accès interdit", "Vous n'avez pas les droits requis pour cette opération.", 403);

    public static readonly ErreurMetier JetonInvalide = new(
        "jeton-invalide", "Jeton invalide", "Le jeton de rafraîchissement est invalide ou expiré.", 401);

    public static readonly ErreurMetier EmailDejaUtilise = new(
        "email-deja-utilise", "E-mail déjà utilisé", "Un compte existe déjà avec cet e-mail.", 409);

    public static readonly ErreurMetier RoleInvalide = new(
        "role-invalide", "Rôle invalide", "Le rôle demandé n'existe pas.", 400);

    public static readonly ErreurMetier ConflitConcurrence = new(
        "conflit-concurrence", "Conflit de concurrence",
        "La ressource a été modifiée simultanément. Veuillez réessayer.", 409);

    public static readonly ErreurMetier ReservationExiste = new(
        "reservation-existe", "Réservation déjà active",
        "Vous avez déjà une réservation active pour ce livre.", 409);

    public static readonly ErreurMetier ReservationIntrouvable = new(
        "reservation-introuvable", "Réservation introuvable", "La réservation demandée n'existe pas.", 404);

    public static readonly ErreurMetier ReservationDejaTraitee = new(
        "reservation-deja-traitee", "Réservation déjà traitée",
        "Cette réservation a déjà été annulée, honorée ou expirée.", 409);

    public static readonly ErreurMetier ReservationNonExpirable = new(
        "reservation-non-expirable", "Réservation non expirée",
        "La fenêtre de retrait de cette réservation n'est pas encore dépassée.", 409);

    public static readonly ErreurMetier LimiteReservationsAtteinte = new(
        "limite-reservations", "Limite de réservations atteinte",
        "Vous ne pouvez pas avoir plus de 3 réservations actives simultanément.", 409);

    public static readonly ErreurMetier ReservationEmpruntEnCours = new(
        "reservation-emprunt-en-cours", "Livre déjà emprunté",
        "Vous empruntez déjà ce livre : il ne peut pas être réservé.", 409);

    public static readonly ErreurMetier EmpruntEnRetardProlongation = new(
        "emprunt-en-retard", "Emprunt en retard",
        "Un emprunt en retard ne peut pas être prolongé.", 409);

    public static readonly ErreurMetier LimiteProlongationsAtteinte = new(
        "limite-prolongations", "Limite de prolongations atteinte",
        "Cet emprunt a déjà été prolongé deux fois.", 409);

    public static readonly ErreurMetier ReservationEnAttente = new(
        "reservation-en-attente", "Réservation en attente",
        "Une réservation attend ce livre : la prolongation est impossible.", 409);

    public static readonly ErreurMetier AmendeIntrouvable = new(
        "amende-introuvable", "Amende introuvable", "L'amende demandée n'existe pas.", 404);

    public static readonly ErreurMetier AmendeDejaPayee = new(
        "amende-deja-payee", "Amende déjà payée", "Cette amende a déjà été réglée.", 409);

    public static readonly ErreurMetier AmendeAnnulee = new(
        "amende-annulee", "Amende annulée", "Cette amende a été annulée.", 409);

    public static readonly ErreurMetier AucuneAmende = new(
        "aucune-amende", "Aucune amende", "Aucune amende n'est due pour cet emprunt.", 400);

    public static readonly ErreurMetier FavoriIntrouvable = new(
        "favori-introuvable", "Favori introuvable", "Ce livre n'est pas dans vos favoris.", 404);

    public static readonly ErreurMetier AvisIntrouvable = new(
        "avis-introuvable", "Avis introuvable", "L'avis demandé n'existe pas.", 404);

    public static readonly ErreurMetier AvisDejaExiste = new(
        "avis-deja-existe", "Avis déjà publié",
        "Vous avez déjà déposé un avis sur ce livre.", 409);

    public static readonly ErreurMetier AvisNonEligible = new(
        "avis-non-eligible", "Avis non éligible",
        "Seuls les membres ayant emprunté ce livre peuvent le commenter.", 403);

    public static readonly ErreurMetier AvisNoteInvalide = new(
        "avis-note-invalide", "Note invalide", "La note doit être comprise entre 1 et 5.", 400);

    public static readonly ErreurMetier AvisCommentaireTropLong = new(
        "avis-commentaire-trop-long", "Commentaire trop long",
        "Le commentaire ne peut pas dépasser 1000 caractères.", 400);

    public static readonly ErreurMetier AvisDejaModere = new(
        "avis-deja-modere", "Avis déjà modéré", "Cet avis a déjà été approuvé ou refusé.", 409);

    public static readonly ErreurMetier AutoSuppressionInterdite = new(
        "auto-suppression-interdite", "Auto-suppression interdite",
        "Vous ne pouvez pas supprimer votre propre compte.", 409);

    public static readonly ErreurMetier ExemplaireIntrouvable = new(
        "exemplaire-introuvable", "Exemplaire introuvable", "L'exemplaire demandé n'existe pas.", 404);

    public static readonly ErreurMetier ExemplaireCodeDuplique = new(
        "exemplaire-code-duplique", "Code-barres déjà utilisé",
        "Un exemplaire avec ce code-barres existe déjà.", 409);

    public static readonly ErreurMetier ExemplaireIndisponible = new(
        "exemplaire-indisponible", "Exemplaire indisponible",
        "Cet exemplaire n'est pas disponible pour cette opération.", 409);

    public static readonly ErreurMetier ExemplaireEmprunte = new(
        "exemplaire-emprunte", "Exemplaire emprunté",
        "Un exemplaire emprunté ne peut pas être retiré de l'inventaire.", 409);

    public static readonly ErreurMetier ExemplaireEtatInvalide = new(
        "exemplaire-etat-invalide", "État d'exemplaire invalide",
        "Cette transition d'état n'est pas autorisée.", 409);

    public static readonly ErreurMetier FichierInvalide = new(
        "fichier-invalide", "Fichier invalide",
        "Le fichier fourni est vide, trop volumineux ou dans un format non pris en charge.", 400);

    public static readonly ErreurMetier FormatCsvInvalide = new(
        "format-csv-invalide", "Format CSV invalide",
        "Le fichier CSV ne respecte pas le format attendu.", 400);

    public static readonly ErreurMetier CodeDeuxFacteursRequis = new(
        "code-2fa-requis", "Code de vérification requis",
        "Un code d'authentification à deux facteurs est requis.", 401);

    public static readonly ErreurMetier CodeDeuxFacteursInvalide = new(
        "code-2fa-invalide", "Code de vérification invalide",
        "Le code d'authentification à deux facteurs est invalide.", 401);

    public static readonly ErreurMetier DeuxFacteursDejaActif = new(
        "deux-facteurs-deja-actif", "Double authentification déjà active",
        "L'authentification à deux facteurs est déjà activée.", 409);

    public static readonly ErreurMetier DeuxFacteursInactif = new(
        "deux-facteurs-inactif", "Double authentification inactive",
        "L'authentification à deux facteurs n'est pas activée.", 409);

    public static readonly ErreurMetier MotDePasseIncorrect = new(
        "mot-de-passe-incorrect", "Mot de passe incorrect",
        "Le mot de passe actuel est incorrect.", 400);

    public static readonly ErreurMetier MotDePasseCompromis = new(
        "mot-de-passe-compromis", "Mot de passe compromis",
        "Ce mot de passe apparaît dans des fuites de données connues. Choisissez-en un autre.", 400);

    public static readonly ErreurMetier SauvegardeImpossible = new(
        "sauvegarde-impossible", "Sauvegarde impossible",
        "La sauvegarde de la base de données n'a pas pu être réalisée.", 409);

    public static readonly ErreurMetier OperationImpossible = new(
        "operation-impossible", "Opération impossible",
        "Cette opération n'est pas possible dans l'état actuel des données.", 409);

    public static readonly ErreurMetier WorkflowActiveNonModifiable = new(
        "workflow-actif-non-modifiable", "Workflow actif non modifiable",
        "Un workflow actif ne peut pas être modifié : désactivez-le ou créez une nouvelle version.", 409);

    public static readonly ErreurMetier WorkflowDejaActive = new(
        "workflow-deja-actif", "Workflow déjà actif",
        "Ce workflow est déjà actif.", 409);

    public static readonly ErreurMetier WorkflowNonActive = new(
        "workflow-non-actif", "Workflow non actif",
        "Seul un workflow actif peut être désactivé.", 409);

    public static readonly ErreurMetier WorkflowGrapheInvalide = new(
        "workflow-graphe-invalide", "Graphe de workflow invalide",
        "Le graphe du workflow ne respecte pas les règles de validation.", 400);

    public static readonly ErreurMetier WorkflowIntrouvable = new(
        "workflow-introuvable", "Workflow introuvable",
        "Le workflow demandé n'existe pas.", 404);

    public static readonly ErreurMetier WorkflowRunIntrouvable = new(
        "workflow-run-introuvable", "Exécution introuvable",
        "L'exécution de workflow demandée n'existe pas.", 404);

    public static readonly ErreurMetier WorkflowRunDejaTermine = new(
        "workflow-run-deja-termine", "Exécution déjà terminée",
        "Cette exécution de workflow est déjà terminée.", 409);

    public static readonly ErreurMetier WorkflowApprobationIntrouvable = new(
        "workflow-approbation-introuvable", "Approbation introuvable",
        "La demande d'approbation demandée n'existe pas.", 404);

    public static readonly ErreurMetier WorkflowApprobationDejaTraitee = new(
        "workflow-approbation-deja-traitee", "Approbation déjà traitée",
        "Cette demande d'approbation a déjà été traitée ou expirée.", 409);

    public static readonly ErreurMetier WorkflowApprobationNonExpiree = new(
        "workflow-approbation-non-expiree", "Approbation non expirée",
        "La fenêtre d'expiration de cette approbation n'est pas dépassée.", 409);

    public static readonly ErreurMetier WorkflowOutboxDejaTraitee = new(
        "workflow-outbox-deja-traitee", "Message d'outbox déjà traité",
        "Ce message d'outbox a déjà été traité.", 409);

    public static readonly ErreurMetier WorkflowCleDejaUtilisee = new(
        "workflow-cle-deja-utilisee", "Clé de workflow déjà utilisée",
        "Un workflow existe déjà avec cette clé.", 409);

    public static readonly ErreurMetier AssistantQuestionInvalide = new(
        "assistant-requete-invalide", "Question invalide",
        "La question doit contenir entre 1 et 2000 caractères valides.", 400);

    public static readonly ErreurMetier AssistantConversationIntrouvable = new(
        "assistant-conversation-introuvable", "Conversation introuvable",
        "La conversation demandée n'existe pas.", 404);

    public static readonly ErreurMetier AssistantMessageIntrouvable = new(
        "assistant-message-introuvable", "Message introuvable",
        "Le message demandé n'existe pas.", 404);

    public static readonly ErreurMetier AssistantSignalementIntrouvable = new(
        "assistant-signalement-introuvable", "Signalement introuvable",
        "Le signalement demandé n'existe pas.", 404);

    public static readonly ErreurMetier AssistantSignalementDejaTraite = new(
        "assistant-signalement-deja-traite", "Signalement déjà traité",
        "Ce signalement a déjà été traité.", 409);

    public static readonly ErreurMetier AssistantLimiteConversations = new(
        "assistant-limite-conversations", "Limite de conversations atteinte",
        "Vous avez atteint le nombre maximum de conversations. Supprimez-en une pour continuer.", 409);

    public static readonly ErreurMetier AssistantQuotaJournalier = new(
        "assistant-quota-journalier", "Quota journalier atteint",
        "Vous avez atteint la limite de questions à l'assistant pour aujourd'hui. Réessayez demain.", 429);

    public static readonly ErreurMetier AssistantIndisponible = new(
        "assistant-indisponible", "Assistant indisponible",
        "Le service d'assistance est momentanément indisponible. Réessayez plus tard.", 503);
}

/// <summary>Erreurs métier courantes et fabriques associées.</summary>
public static class ErreursMetier
{
    public static ErreurMetier PlusDExemplairesDisponibles => ErreurMetier.PlusDExemplairesDisponibles;

    public static ErreurMetier StockIncoherent => ErreurMetier.StockIncoherent;

    public static ErreurMetier DejaRendu => ErreurMetier.DejaRendu;

    public static ErreurMetier ParametreInvalide => ErreurMetier.ParametreInvalide;

    public static ErreurMetier ReservationExiste => ErreurMetier.ReservationExiste;

    public static ErreurMetier ReservationIntrouvable => ErreurMetier.ReservationIntrouvable;

    public static ErreurMetier ReservationDejaTraitee => ErreurMetier.ReservationDejaTraitee;

    public static ErreurMetier ReservationNonExpirable => ErreurMetier.ReservationNonExpirable;

    public static ErreurMetier LimiteReservationsAtteinte => ErreurMetier.LimiteReservationsAtteinte;

    public static ErreurMetier ReservationEmpruntEnCours => ErreurMetier.ReservationEmpruntEnCours;

    public static ErreurMetier EmpruntEnRetardProlongation => ErreurMetier.EmpruntEnRetardProlongation;

    public static ErreurMetier LimiteProlongationsAtteinte => ErreurMetier.LimiteProlongationsAtteinte;

    public static ErreurMetier ReservationEnAttente => ErreurMetier.ReservationEnAttente;

    public static ErreurMetier AmendeIntrouvable => ErreurMetier.AmendeIntrouvable;

    public static ErreurMetier AmendeDejaPayee => ErreurMetier.AmendeDejaPayee;

    public static ErreurMetier AmendeAnnulee => ErreurMetier.AmendeAnnulee;

    public static ErreurMetier AucuneAmende => ErreurMetier.AucuneAmende;

    public static ErreurMetier FavoriIntrouvable => ErreurMetier.FavoriIntrouvable;

    public static ErreurMetier AvisIntrouvable => ErreurMetier.AvisIntrouvable;

    public static ErreurMetier AvisDejaExiste => ErreurMetier.AvisDejaExiste;

    public static ErreurMetier AvisNonEligible => ErreurMetier.AvisNonEligible;

    public static ErreurMetier AvisNoteInvalide => ErreurMetier.AvisNoteInvalide;

    public static ErreurMetier AvisCommentaireTropLong => ErreurMetier.AvisCommentaireTropLong;

    public static ErreurMetier AvisDejaModere => ErreurMetier.AvisDejaModere;

    public static ErreurMetier ExemplaireIntrouvable => ErreurMetier.ExemplaireIntrouvable;

    public static ErreurMetier ExemplaireCodeDuplique => ErreurMetier.ExemplaireCodeDuplique;

    public static ErreurMetier ExemplaireIndisponible => ErreurMetier.ExemplaireIndisponible;

    public static ErreurMetier ExemplaireEmprunte => ErreurMetier.ExemplaireEmprunte;

    public static ErreurMetier ExemplaireEtatInvalide => ErreurMetier.ExemplaireEtatInvalide;

    public static ErreurMetier FichierInvalide => ErreurMetier.FichierInvalide;

    public static ErreurMetier FormatCsvInvalide => ErreurMetier.FormatCsvInvalide;

    public static ErreurMetier CodeDeuxFacteursRequis => ErreurMetier.CodeDeuxFacteursRequis;

    public static ErreurMetier CodeDeuxFacteursInvalide => ErreurMetier.CodeDeuxFacteursInvalide;

    public static ErreurMetier DeuxFacteursDejaActif => ErreurMetier.DeuxFacteursDejaActif;

    public static ErreurMetier DeuxFacteursInactif => ErreurMetier.DeuxFacteursInactif;

    public static ErreurMetier MotDePasseIncorrect => ErreurMetier.MotDePasseIncorrect;

    public static ErreurMetier MotDePasseCompromis => ErreurMetier.MotDePasseCompromis;

    public static ErreurMetier SauvegardeImpossible => ErreurMetier.SauvegardeImpossible;

    public static ErreurMetier OperationImpossible => ErreurMetier.OperationImpossible;

    public static ErreurMetier WorkflowActiveNonModifiable => ErreurMetier.WorkflowActiveNonModifiable;

    public static ErreurMetier WorkflowDejaActive => ErreurMetier.WorkflowDejaActive;

    public static ErreurMetier WorkflowNonActive => ErreurMetier.WorkflowNonActive;

    public static ErreurMetier WorkflowGrapheInvalide => ErreurMetier.WorkflowGrapheInvalide;

    public static ErreurMetier WorkflowIntrouvable => ErreurMetier.WorkflowIntrouvable;

    public static ErreurMetier WorkflowRunIntrouvable => ErreurMetier.WorkflowRunIntrouvable;

    public static ErreurMetier WorkflowRunDejaTermine => ErreurMetier.WorkflowRunDejaTermine;

    public static ErreurMetier WorkflowApprobationIntrouvable => ErreurMetier.WorkflowApprobationIntrouvable;

    public static ErreurMetier WorkflowApprobationDejaTraitee => ErreurMetier.WorkflowApprobationDejaTraitee;

    public static ErreurMetier WorkflowApprobationNonExpiree => ErreurMetier.WorkflowApprobationNonExpiree;

    public static ErreurMetier WorkflowOutboxDejaTraitee => ErreurMetier.WorkflowOutboxDejaTraitee;

    public static ErreurMetier WorkflowCleDejaUtilisee => ErreurMetier.WorkflowCleDejaUtilisee;

    public static ErreurMetier AssistantQuestionInvalide => ErreurMetier.AssistantQuestionInvalide;

    public static ErreurMetier AssistantConversationIntrouvable => ErreurMetier.AssistantConversationIntrouvable;

    public static ErreurMetier AssistantMessageIntrouvable => ErreurMetier.AssistantMessageIntrouvable;

    public static ErreurMetier AssistantSignalementIntrouvable => ErreurMetier.AssistantSignalementIntrouvable;

    public static ErreurMetier AssistantSignalementDejaTraite => ErreurMetier.AssistantSignalementDejaTraite;

    public static ErreurMetier AssistantLimiteConversations => ErreurMetier.AssistantLimiteConversations;

    public static ErreurMetier AssistantQuotaJournalier => ErreurMetier.AssistantQuotaJournalier;

    public static ErreurMetier AssistantIndisponible => ErreurMetier.AssistantIndisponible;

    public static ErreurMetier ExemplairesInvalide => new(
        "exemplaires-invalide",
        "Nombre d'exemplaires invalide",
        "Le nombre d'exemplaires doit être supérieur ou égal à 1.",
        400);

    public static ErreurMetier UtilisateurRequis => new(
        "utilisateur-requis",
        "Utilisateur requis",
        "L'identifiant de l'utilisateur est obligatoire.",
        400);

    public static ErreurMetier ChampRequis(string champ) => new(
        "champ-requis",
        "Champ requis",
        $"Le champ '{champ}' est obligatoire.",
        400);

    public static ErreurMetier ExemplaireCodeRequis => new(
        "exemplaire-code-requis",
        "Code-barres requis",
        "Le code-barres de l'exemplaire est obligatoire.",
        400);
}

/// <summary>Résultat sans valeur de retour.</summary>
#pragma warning disable CA1000
public sealed class Resultat
{
    private Resultat(ErreurMetier? erreur) => Erreur = erreur;

    public ErreurMetier? Erreur { get; }
    public bool EstSucces => Erreur is null;

    public static Resultat Succes() => new(null);
    public static Resultat Echec(ErreurMetier erreur) => new(erreur);

    public static implicit operator Resultat(ErreurMetier erreur) => Echec(erreur);
}
#pragma warning restore CA1000

/// <summary>Conteneur de résultat fonctionnel : les refus métier ne sont pas des exceptions.</summary>
#pragma warning disable CA1000
public sealed class Resultat<T>
{
    private Resultat(T? valeur, ErreurMetier? erreur)
    {
        Valeur = valeur;
        Erreur = erreur;
    }

    public T? Valeur { get; }
    public ErreurMetier? Erreur { get; }
    public bool EstSucces => Erreur is null;

    public static Resultat<T> Succes(T valeur) => new(valeur, null);
    public static Resultat<T> Echec(ErreurMetier erreur) => new(default, erreur);

    public static implicit operator Resultat<T>(ErreurMetier erreur) => Echec(erreur);
}
#pragma warning restore CA1000
