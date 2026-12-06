# ADR 0012 — Fonctionnalités étendues (vague « ALL »)

- **Statut** : Accepté
- **Date** : 2026-12-06

## Contexte

Après la base (catalogue, emprunts, auth BFF/JWT), la demande « ALL » couvre :
réservations, prolongations, notifications, amendes, favoris, avis modérés,
statistiques, recommandations, tableau de bord KPI, import/export CSV, rapports
PDF, inventaire physique, journal d'audit, 2FA TOTP, vérification HIBP,
sauvegardes, OpenTelemetry, tests E2E Playwright, pagination serveur, FTS5,
couvertures téléversables, thème sombre et client API typé.

## Décision

1. **Domaine** : nouveaux agrégats `Reservation`, `Notification`, `Amende`
   (montant en centimes), `Favori`, `Avis`, `Exemplaire`, `JournalAudit` ;
   `Emprunt` gagne `Prolonger()` (2 max, refus si retard ou file d'attente) et
   l'affectation optionnelle d'un `Exemplaire` ; `Livre` gère le stock à
   l'ajout/retrait d'exemplaires.
2. **Zéro nouvelle dépendance externe** (règle AGENTS 8) :
   - TOTP RFC 6238 (HMAC-SHA1, tolérance ±1 pas) implémenté dans Infrastructure.
   - PDF minimaliste (PDF 1.4, Helvetica, xref) dans Application.
   - Parseur/écrivain CSV maison (`;`, guillemets, BOM UTF-8).
   - HIBP via `IHttpClientFactory` existant (k-anonymat SHA-1, fail-open).
   - OpenTelemetry limité aux packages déjà présents dans `Directory.Packages.props`.
3. **Amendes** : 0,50 €/jour commencé au retour d'un emprunt en retard,
   plafond 15 €, paiement par le membre, annulation par le personnel.
4. **Avis** : réservés aux membres ayant emprunté le livre, un avis par
   couple (membre, livre), modération avant publication + notification.
5. **Réservations** : 3 actives max, file d'attente F.I.F.O., fenêtre de
   retrait de 3 jours, expiration, notification à la mise à disposition.
6. **Audit** : middleware API qui journalise toute mutation (`méthode chemin`,
   statut, auteur JWT, IP) dans `JournalAudit` — append-only, pas de GET
   destructif, aucun corps/secret journalisé ; consultation paginée.
7. **2FA** : secret TOTP sur `AppUser.TotpSecret`, activation après validation
   d'un code, désactivation (mot de passe + code), code exigé à la connexion
   (`code-2fa-requis` 401) — la BFF relaie le champ `CodeTotp`.
8. **Persistance** : ADR 0011 maintenu (SQLite = `EnsureCreatedAsync`, SQL
   Server = `MigrateAsync`, migration `FonctionnalitesEtendues` versionnée) ;
   FTS5 (SQLite) créé/entretenu au démarrage avec triggers + `rebuild`, la
   recherche catalogue passe par `MATCH` paramétré (requête neutralisée) ;
   SQL Server garde `LIKE`. Les `ORDER BY` sur `DateTimeOffset` sont évités en
   SQL (non traduits par SQLite) : tri par `Id` ou en mémoire.
9. **Couvertures** : stockage local (`covers/`), JPEG/PNG/WebP ≤ 2 Mo
   contrôlés par signature binaire, servies par `GET /api/livres/{id}/couverture`.
10. **Sauvegardes** : `VACUUM INTO` (SQLite) / `BACKUP DATABASE` (SQL Server),
    fichiers horodatés dans `sauvegardes/`, déclenchées par un Admin.
11. **E2E** : projet `MediaLib.E2E` (Playwright, Chromium headless) activé par
    `E2E_BASE_URL` ; sans cette variable, les scénarios sont signalés
    `Skipped` (jamais falsifiés).
12. **Thème sombre** : `data-theme` sur `<html>`, persistance
    `localStorage`, respect de `prefers-color-scheme`, script `js/theme.js`
    chargé avant Blazor pour éviter le flash ; variables CSS réutilisées.

## Conséquences

### Positives

- Toutes les fonctionnalités demandées sont livrées sans dépendance additionnelle.
- L'inventaire physique reste optionnel : un livre sans exemplaire garde son stock agrégé.
- L'audit est systématique et non falsifiable depuis l'application.
- Le parcours membre (réserver → être notifié → emprunter → commenter) est complet.

### Négatives

- Le générateur PDF ne couvre que texte/tableau simple (pas d'images).
- HIBP est fail-open : indisponibilité réseau ne bloque pas l'inscription.
- FTS5 est reconstruit à chaque démarrage SQLite (coût négligeable à cette échelle).
- Les tests E2E nécessitent un environnement lancé + navigateurs Playwright.

## Validation

- `./07-dev/verify.sh` (build strict + tests + format).
- Smoke manuel : connexion BFF, `/api/notifications`, `/api/reservations`,
  `/api/statistiques/tableau-de-bord`, export/import CSV, PDF, sauvegarde,
  upload de couverture, garde 403 membre sur `/admin/audit`.
- `E2E_BASE_URL=https://localhost:5082 dotnet test tests/MediaLib.E2E` après
  `pwsh tests/MediaLib.E2E/bin/Release/net10.0/playwright.ps1 install chromium`.
