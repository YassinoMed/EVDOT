---
titre: Base de données de MediaLib
audience: personnel
type: technique
mots-cles: base de données, SQLite, SQL Server, migrations, contraintes, FTS5
source-ui: /
---

# Base de données de MediaLib

## Deux fournisseurs

- **SQLite** en développement local (`medialib.db`) : schéma créé au démarrage
  (`EnsureCreated`), index plein-texte **FTS5** entretenu par des triggers.
- **SQL Server** en production (docker-compose fourni) : piloté par
  **migrations** EF Core, avec réessai automatique sur erreur transitoire.

## Principales tables

`Livres` (ISBN unique, contrainte de stock 0 ≤ disponibles ≤ total, version de
concurrence), `Auteurs`, `Categories` (libellé unique), `Emprunts`,
`Exemplaires` (code-barres unique, état), `Reservations`, `Amendes`
(montants en centimes), `Favoris` (unicité membre+livre), `Avis` (unicité
membre+livre, modération), `Notifications`, `RefreshTokens` (hash unique,
famille), `JournalAudit`, plus les tables Identity et l'index RAG
(`Assistant*`).

## Garde-fous d'intégrité

- **Contraintes en base** : unicité (ISBN, code-barres, e-mail), bornes de stock,
  clé de contrôle métier dans les entités.
- **Concurrence** : emprunts en transaction sérialisable avec réessai ;
  violations d'unicité traduites en 409 (jamais 500) ; version de ligne sur
  SQL Server.
- **Suppressions restreintes** : impossible de supprimer un auteur/catégorie
  référencé par des livres, ou un livre lié à des emprunts.

## Règles du projet

Aucune migration **destructrice** : évolution additive, compatibilité
ascendante, sauvegarde avant opération, stratégie de retour documentée.
Le seed de démonstration reste désactivé par défaut.
