# ADR 0007 — Base de données & tests d'intégration
- **Statut** : Accepté
## Décision
Dev local : SQLite possible. Cible de référence et tests d'intégration : SQL Server (ou Postgres) via **Testcontainers**, car SQLite diffère sur concurrence, `rowversion` et collations. Migrations EF Core appliquées au démarrage en dev uniquement.
## Conséquences
+ Tests fidèles à la prod · − Docker requis en CI/local.
