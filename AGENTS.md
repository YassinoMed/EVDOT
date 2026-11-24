# AGENTS.md — Règles racine (à placer à la racine du dépôt)

## Contexte
MediaLib : médiathèque. .NET 10, ASP.NET Core 10 Minimal APIs, EF Core, Identity, JWT, Blazor Web App (Auto). Spécification : `docs/` + énoncé du mini-projet.

## Commandes de vérification (source de vérité)
- Build strict : `dotnet build -warnaserror`
- Tests : `dotnet test --no-build`
- Format : `dotnet format --verify-no-changes`
- Tout-en-un : `./07-dev/verify.sh` (voir `06-loops/`)
Aucune tâche n'est « terminée » si l'une de ces commandes échoue.

## Règles non négociables
1. Le client Blazor ne référence **jamais** `MediaLib.Api` ni les entités EF : uniquement `MediaLib.Shared` (DTO/contrats).
2. Aucune logique métier dans les endpoints : elle vit dans les services/handlers du domaine/application.
3. Toute erreur HTTP = `ProblemDetails` (RFC 9457). Codes : 200, 201+Location, 204, 400, 401, 403, 404, 409, 429.
4. Aucun secret en clair dans le dépôt (User Secrets / variables d'environnement).
5. Toute règle de gestion de l'énoncé a **au moins un test** qui la nomme.
6. Tout choix structurant → un ADR dans `03-decisions/`.
7. Un changement = un commit atomique (Conventional Commits).
8. Ne pas ajouter de dépendance sans ADR ou justification dans la PR.
9. Ne jamais désactiver un test, un warning ou une règle d'analyse pour « faire passer ».
10. En cas d'ambiguïté de spec : poser la question / noter l'hypothèse dans `08-resultats/journal.md`, ne pas inventer silencieusement.

## Ordre de lecture pour un agent
`AGENTS.md` → `01-plans/00-plan-maitre.md` → ADR pertinents → `02-architecture/*` pertinents → story du backlog → `05-prompts/`.

## Définition de « fini »
Voir `04-regles/definition-of-done.md`.
