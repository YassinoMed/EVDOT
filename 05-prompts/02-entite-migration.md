**Contexte** : docs/02-architecture/02-modele-domaine.md ; ADR 0001, 0007.
**Tâche** : implémenter {{Entité}} avec ses invariants dans `MediaLib.Domain`, sa configuration `IEntityTypeConfiguration` dans `Infrastructure`, et la migration `{{NomMigration}}`.
**Contraintes** : constructeur/fabrique qui garantit les invariants (pas de setters publics sur les champs invariants) ; index/contraintes en base (unique, CHECK, FK Restrict) ; `RowVersion` sur Livre ; aucun type EF dans `Domain`.
**Tests d'abord** : invariants {{R*}} en unitaire ; contrainte base vérifiée en intégration (Testcontainers).
**Fin** : `dotnet ef migrations script` relu et collé en commentaire de PR ; verify vert.
