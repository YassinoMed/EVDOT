# SQLite baseline — STAB-06 (2026-12-13)

## Rôle du fichier `src/MediaLib.Api/medialib.db`

| Élément | État |
|---|---|
| Nature | Base SQLite de **développement local**, suivie dans Git (fixture de démonstration avec 30 livres seedés et comptes de test) |
| Création du schéma | `EnsureCreatedAsync` au démarrage en Development (ADR 0011) ; **pas** de migrations EF sous SQLite |
| Tables assistant | Ajoutées au premier démarrage du 12-12 par `AssistantSchemaInitializer` (DDL `CREATE TABLE IF NOT EXISTS` strictement additif, ADR 0014) — vérifié en live : données existantes intactes |
| WAL | `medialib.db-wal` / `-shm` apparaissent pendant l'exécution des serveurs ; commités ou non, ils ne doivent jamais être supprimés manuellement pendant qu'un serveur tourne |
| Production | SQL Server via migrations (`InitialCreate` + `AddAssistantRag`) ; SQLite n'est jamais la base de production |

## Décision d'ownership (validée par l'exploitant — « Go all » du 2026-12-13)

- Le fichier reste **suivi** et sert de fixture de démo reproductible ; il évolue uniquement
  par des opérations non destructives (seed, tables additives).
- Aucune migration destructive ni `Down()` ne sera exécutée sur ce fichier.
- Les données personnelles de test qu'il contient sont fictives (comptes seedés).

## Stratégie de sauvegarde

- Script **`07-dev/backup-sqlite.sh`** : copie cohérente via la commande officielle
  `sqlite3 .backup` (WAL-safe), vérification `PRAGMA integrity_check` + comptage `Livres`,
  rétention des 10 dernières sauvegardes.
- Destination par défaut `~/medialib-backups` (**hors dépôt** : pas de binaire volumineux
  versionné). Exécuter **avant** toute opé de schéma ou de seed massif.
- Restauration : copier la sauvegarde sur `src/MediaLib.Api/medialib.db` serveurs arrêtés,
  puis relancer l'application (l'initializer ajoute les tables manquantes si la sauvegarde
  est antérieure) — testé : sauvegarde du 2026-12-13 (30 livres, intégrité ok).

## Contrôles effectués (preuves)

1. Smoke live 12-12/13-12 : `/health/ready` 200 sur la base réelle, 6 tables assistant
   créées, 30 livres préservés, 401/403/503/200 conformes sur les endpoints assistant.
2. DDL idempotent vérifié sur copie : deuxième exécution sans effet de bord, 30 livres.
3. Sauvegarde exécutée : `~/medialib-backups/medialib-20261213-060010.db`
   (intégrité `ok`, 30 livres, 360 448 octets).
