# Inventaire composants & shells — G3 (2026-12-13)

## Shells (par rôle, `MainLayout` + `NavMenu`)

| Shell | Routage | Sections de menu | État |
|---|---|---|---|
| Anonyme | `AuthorizeView` non-autorisé | Découvrir (Accueil, Catalogue) | ✔ existant |
| Membre | rôle ∈ {Membre, Bibliothecaire, Admin} | Mon espace : Assistant, Emprunts, Réservations, Favoris, Notifications, Amendes, Statistiques, Sécurité | ✔ existant |
| Bibliothécaire | `PeutGererCatalogue` | Gestion : Tableau de bord, Livres, Inventaire, Auteurs, Catégories, Suivi des emprunts, Modération des avis | ✔ existant |
| Admin | `EstAdmin` | Administration : Utilisateurs, Assistant, Journal d'audit, Maintenance | ✔ existant |

Le shell est unique (`MainLayout`) avec menus conditionnels par rôle — aucun shell dupliqué.
Mobile : tiroir `sidebar--open` + backdrop, cible 44 px, `data-lenis-prevent`.

## Primitives partagées (`Components/`)

| Composant | Rôle | ARIA/clavier | Tests | Écart G3 |
|---|---|---|---|---|
| `ConfirmationModal` | dialogue de confirmation destructive | `role=dialog`, `aria-modal`, focus initial sur Annuler, **Escape = annulation, piège Tab/Shift+Tab** (déjà implémenté) | 4 bUnit ✔ (dont Escape et piège) | preuve focus réel via Playwright (suite) |
| `Pagination` | navigation paginée | `aria-current="page"`, `aria-label="Page N"` | 3 bUnit ✔ | **bug capture variable corrigé** (tous les liens invoquaient `TotalPages+1`) |
| `Skeleton` | chargements | décoratif (aucun aria-live) | 1 bUnit ✔ | — |
| `ThemeToggle` | thème clair/sombre | `aria-pressed`, libellé dynamique | 1 bUnit ✔ | mode « système » explicite (G3 suite) |
| `NotificationBell` | compteur notifications | compteur `aria-live` à vérifier | — | test bUnit (G3 suite) |
| `UserMenu` | menu compte | à auditer (focus, Escape) | — | audit clavier (G3 suite) |

## Patterns de pages (réutilisés, non dupliqués)

`page-header` (eyebrow/titre/description + action), `state-panel` (vide/erreur avec
réessayer), `alert--success/--error` (role=status/alert), `stat-grid`/`stat-card`,
`panel`, `table`, `form-label`/`form-input`, `validation-message`, `spinner` + `page-loading`,
`skeleton`, `badge`, `btn` (primary/outline/ghost, 44 px).

## Pages couvertes par ces patterns — 24 routes

Accueil, Catalogue, Détail livre, Connexion, Inscription, Mes emprunts/réservations/
favoris/amendes/notifications, Profil (statistiques, sécurité), Assistant,
Admin (Assistant, Utilisateurs, Audit, Maintenance), Gestion (Tableau de bord, Livres,
Inventaire, Auteurs, Catégories, Emprunts, Avis), NotFound.

## Thèmes & responsive

- Thème clair/sombre : tokens `:root[data-theme="dark"]`, préférence système + bascule.
- Breakpoints : `74rem` (réduction), `56rem` (tablette), `40rem` (mobile), `720px` (grilles).
- Motion : amélioration progressive vendored, `prefers-reduced-motion` respecté (ADR 0013).

## Feuille de route G3 restante (suite)

1. Tests bUnit `NotificationBell` / `UserMenu` + audit clavier.
2. Mode « système » explicite du `ThemeToggle` (clair/sombre/système, boucle à 3 états).
3. Parcours Playwright exécutés (clavier, responsive 390 px, shell par rôle, axe-core)
   avec serveurs démarrés — l'attribut `E2eFact` les active dès `E2E_BASE_URL` est fourni.
   (Le piège de focus du modal est déjà implémenté côté composant ; sa preuve réelle
   `FocusAsync` requiert un navigateur.)
