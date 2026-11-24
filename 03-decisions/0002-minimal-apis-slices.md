# ADR 0002 — Minimal APIs en tranches verticales
- **Statut** : Accepté
## Contexte
Énoncé autorise `TypedResults` ou `ActionResult<T>`. OpenAPI natif .NET 10 supporte Minimal APIs.
## Décision
Minimal APIs, `MapGroup` par ressource, un fichier par cas d'usage, `TypedResults` + `Results<...>` pour que OpenAPI déduise les réponses.
## Conséquences
+ Contrats de réponse explicites et documentés · + moins de cérémonie · − convention d'équipe à tenir (un cas d'usage = un fichier).
## Vérification
Snapshot OpenAPI ; revue : aucun `IResult` non typé.
