**Contexte** : docs/02-architecture/05-frontend-blazor.md ; ADR 0005/0006 ; page {{Nom}} du tableau de l'énoncé.
**Tâche** : implémenter la page/composant {{Nom}}.
**Contraintes** : DTO de `MediaLib.Shared` uniquement ; client API typé ; états chargement/vide/erreur ; `EditForm` + `DataAnnotationsValidator` ; erreurs serveur mappées sur les champs ; accès via `[Authorize(Roles=...)]` + `AuthorizeView` ; compatible rendu Auto (pas de service serveur direct) ; accessible (labels, focus).
**Tests** : bUnit (rendu par rôle, validation, appel API simulé) ; point E2E si parcours clé.
**Fin** : verify vert ; capture d'écran jointe.
