# Journal de bord
Entrée type : `AAAA-MM-JJ · story · type (hypothèse|écart|incident|leçon|décision) · texte · suite`

- (exemple) 2026-11-24 · E0-1 · hypothèse · l'énoncé cite `MediaLib.sln`; on utilise le format accepté par l'enseignant · confirmer.
- 2026-11-24 · E1-E4 · décision · le retour d'un emprunt est autorisé à son propriétaire (404 pour la ressource d'autrui), et les comptes verrouillés/désactivés répondent avec un 401 générique afin de respecter les statuts autorisés par `AGENTS.md` · contrat API et ADR 0010 mis à jour.
- 2026-11-24 · E1-E4 · hypothèse · toutes les listes paginées sont bornées à 100 éléments et les tris sont des listes blanches, car le contrat initial ne précisait la pagination que pour les livres · contrat API mis à jour, tests à ajouter.
- 2026-12-05 · E5 · décision · vague « ALL » : TOTP RFC 6238, générateur PDF 1.4 et parseur CSV implémentés en interne plutôt que d'ajouter des dépendances (règle AGENTS 8) · ADR 0012.
- 2026-12-05 · E5 · décision · l'audit des mutations est réalisé par un middleware API (méthode, chemin, statut, auteur, IP) plutôt que dans chaque service : couverture systématique, aucune logique métier dans les endpoints · ADR 0012.
- 2026-12-06 · E5 · incident · SQLite ne traduit pas `ORDER BY` sur `DateTimeOffset` (500 sur les réservations) · tri par `Id` (ordre d'insertion) ou pagination en mémoire pour SQLite ; SQL Server garde le tri SQL · corrigé et testé en smoke.
- 2026-12-06 · E5 · incident · `TrouverParIsbnAsync` comparait `Isbn.Valeur` (intraduisible via le value converter) · comparaison sur le value object entier `l.Isbn == Isbn.FromValue(...)` · corrigé.
- 2026-12-06 · E5 · leçon · l'ADR 0011 (SQLite = EnsureCreated) reste la source de vérité : la tentative de `MigrateAsync` sous SQLite échoue sur les annotations SQL Server du snapshot · bifurcation conservée, FTS5 appliqué au démarrage SQLite.
- 2026-12-06 · E5 · décision · tests E2E Playwright activés par `E2E_BASE_URL` : sans environnement démarré, ils sont `Skipped` (jamais simulés), avec script `07-dev/e2e.sh` · ADR 0012.
