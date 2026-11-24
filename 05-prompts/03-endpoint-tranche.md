**Contexte** : docs/02-architecture/03-contrat-api.md ligne `{{METHODE ROUTE}}` ; ADR 0002/0003/0008.
**Tâche** : implémenter l'endpoint en tranche verticale `Api/Features/{{Ressource}}/{{CasDUsage}}.cs`.
**Contraintes** :
- `TypedResults` + `Results<...>` couvrant TOUS les codes du contrat ;
- `WithName`, `WithSummary`, `WithTags` ; politique d'autorisation du contrat ;
- logique dans le service applicatif, pas dans l'endpoint ;
- erreurs métier → `ProblemDetails` (409 pour conflit de règle) ;
- l'identifiant utilisateur vient du jeton.
**Tests d'abord** : succès, validation (400), 401, 403, 404, 409 selon applicable, + ligne de matrice d'autorisation.
**Fin** : snapshot OpenAPI mis à jour et diff commenté ; verify vert.
