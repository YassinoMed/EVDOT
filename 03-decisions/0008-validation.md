# ADR 0008 — Validation
- **Statut** : Accepté
## Décision
DataAnnotations sur les DTO de `Shared` (réutilisées par `EditForm`), activées côté API via la validation native des Minimal APIs de .NET 10. FluentValidation n'est ajouté que pour des règles inter-champs ou dépendantes de la base, par ADR dédié.
## Conséquences
+ Une seule source de vérité de validation front/back · − expressivité limitée des attributs.
