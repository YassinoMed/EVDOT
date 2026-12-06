# ADR 0011 — Bootstrap EF Core par provider

- **Statut** : Accepté
- **Date** : 2026-11-25

## Contexte

SQL Server est la cible de référence et dispose de migrations EF Core versionnées. SQLite est réservé au développement local et aux tests fonctionnels rapides. Les deux providers ne partagent pas les mêmes primitives : `rowversion`, les types de colonnes et certains index SQL Server n'ont pas d'équivalent exact sur SQLite. Appliquer la migration SQL Server à une base SQLite échoue donc au démarrage.

## Décision

- SQL Server utilise exclusivement `Database.MigrateAsync()` et les migrations du projet `MediaLib.Infrastructure`.
- SQLite utilise `Database.EnsureCreatedAsync()` à partir du même `AppDbContext` lors du bootstrap de développement.
- Le modèle EF est ajusté au provider : `Livre.RowVersion` est un jeton SQL Server et est ignoré du schéma SQLite.
- Les données de référence du catalogue restent communes aux deux providers et sont produites par `DataSeeder`.
- La cible de référence et les tests de concurrence restent SQL Server via Testcontainers ; SQLite ne vaut pas preuve de compatibilité SQL Server.

## Conséquences

### Positives

- Le chemin local SQLite démarre sans appliquer une migration SQL Server incompatible.
- Les migrations SQL Server restent la source de vérité du schéma de production.
- Le test d'intégration `SqliteDatabaseBootstrapTests` protège la bifurcation de bootstrap.

### Négatives

- Une base SQLite déjà créée n'est pas mise à jour automatiquement par `EnsureCreatedAsync` ; elle doit être supprimée lorsque le modèle local change.
- Les divergences propres à SQL Server (contraintes, concurrence, types) ne sont vérifiées que dans la suite Testcontainers.

## Validation

- `dotnet test tests/MediaLib.Api.IntegrationTests/MediaLib.Api.IntegrationTests.csproj --filter FullyQualifiedName~SqliteDatabaseBootstrapTests`
- `dotnet tool run dotnet-ef migrations has-pending-model-changes --project src/MediaLib.Infrastructure/MediaLib.Infrastructure.csproj --startup-project src/MediaLib.Api/MediaLib.Api.csproj`
