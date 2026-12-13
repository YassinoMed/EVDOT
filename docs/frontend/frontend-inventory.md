# Inventaire frontend — pages, composants, services

## 1. Pages (25 routes)

| # | Route | Fichier | Rôles | Fonctions clés | Qualité |
|---|---|---|---|---|---|
| 1 | `/` | `Pages/Accueil.razor` | public | vitrine, CTA catalogue/connexion | OK |
| 2 | `/catalogue` | `Pages/Catalogue.razor` | public | recherche titre/auteur, filtre catégorie, tri, pagination serveur (FTS5), cartes | OK |
| 3 | `/livres/{id:int}` | `Pages/DetailLivre.razor` | public + membre + personnel | détail, note moyenne, emprunt, réservation, favori, avis, upload couverture (personnel) | OK, page dense → à découper |
| 4 | `/connexion` | `Pages/Connexion.razor` | public | login BFF, champ TOTP conditionnel (code `code-2fa-*`) | OK |
| 5 | `/inscription` | `Pages/Inscription.razor` | public | création compte Membre | OK |
| 6 | `/not-found` | `Pages/NotFound.razor` | public | 404 | OK |
| 7 | `/emprunts/mes-emprunts` | `Pages/MesEmprunts.razor` | membre | prêts actifs/historique, retard, prolongation (2 max) | OK |
| 8 | `/reservations` | `Pages/MesReservations.razor` | membre | file, rang, fenêtre retrait, annulation | OK |
| 9 | `/favoris` | `Pages/MesFavoris.razor` | membre | collection, retrait | OK |
| 10 | `/amendes` | `Pages/MesAmendes.razor` | membre | solde, motif, statut, « payer » (déclaration backend) | ⚠️ sémantique paiement à trancher |
| 11 | `/notifications` | `Pages/Notifications.razor` | membre | liste, marquer lu / tout lu | OK |
| 12 | `/profil/statistiques` | `Pages/Profil/Statistiques.razor` | membre | KPI, catégorie/auteur favoris, graphique 12 mois | OK |
| 13 | `/profil/securite` | `Pages/Profil/Securite.razor` | authentifié | mdP (HIBP), 2FA initier/activer/désactiver | OK |
| 14 | `/profil` | `Pages/Profil/Informations.razor` | authentifié | modifier e-mail/nom/prénom (`PUT /api/compte/profil`, 409 si e-mail pris) | OK |
| 15 | `/gestion/tableau-de-bord` | `Pages/Gestion/TableauDeBord.razor` | personnel | KPI opérationnels, exports PDF/CSV | OK |
| 16 | `/gestion/livres` | `Pages/Gestion/Livres.razor` | personnel | CRUD livres | OK |
| 17 | `/gestion/inventaire` | `Pages/Gestion/Inventaire.razor` | personnel | exemplaires par livre, états, stock synchronisé | OK |
| 18 | `/gestion/auteurs` | `Pages/Gestion/Auteurs.razor` | personnel | CRUD auteurs | OK |
| 19 | `/gestion/categories` | `Pages/Gestion/Categories.razor` | personnel | CRUD catégories | OK |
| 20 | `/gestion/emprunts` | `Pages/Gestion/SuiviEmprunts.razor` | personnel | filtre retard, retour, pagination, lien PDF | OK |
| 21 | `/gestion/avis` | `Pages/Gestion/Avis.razor` | personnel | file de modération, approuver/refuser | OK |
| 22 | `/gestion/import` | `Pages/Gestion/ImportCatalogue.razor` | personnel | import CSV, rapport d'erreurs | OK |
| 23 | `/admin/utilisateurs` | `Pages/Admin/Administration.razor` | admin | rôles, activation, auto-protection | OK |
| 24 | `/admin/audit` | `Pages/Admin/JournalAudit.razor` | admin | journal paginé, filtre action | OK |
| 25 | `/admin/maintenance` | `Pages/Admin/Maintenance.razor` | admin | sauvegardes (créer/lister) | OK |

## 2. Composants partagés (`Web.Client/Components/`)

| Composant | Usage | Observation |
|---|---|---|
| `ConfirmationModal` | Livres/Auteurs/Catégories/Administration + 2 tests bUnit | dialog aria-modal, focus cancel/confirm |
| `Pagination` | Catalogue seulement | `<a href="#">` + pas de bornes/ellipses → à reprendre |
| `Skeleton` | toutes les listes | OK |
| `UserMenu` | topbar | OK |
| `ThemeToggle` | topbar | OK (JS interop) |
| `NotificationBell` | topbar | refresh sur navigation, sans timer |

## 3. Services frontend

| Service | Rôle |
|---|---|
| `IBffTransport` + `BrowserBffTransport` / `ServerBffTransport` | transport same-origin (CSRF auto en WASM) |
| `BffApiClient` (base) | GET/Send JSON, `EnsureSuccessAsync` → `ApiException` |
| `ApiException` | ProblemDetails normalisés (+ champ `code`) |
| `PersistentAuthenticationStateProvider` | état auth côté WASM (claims SSR) |
| `RevalidatingServerAuthenticationStateProvider` | revalidation serveur |
| `ApiValidation` | projection erreurs de validation → `EditContext` |

## 4. CSS / JS

- `app.css` (2 048 l.) : tokens `--md-*` (couleurs, rayons, ombres), thème `:root[data-theme="dark"]`, composants (boutons, tables, formulaires, modals, badges, bar-chart, toasts absents), breakpoints mobiles, `prefers-reduced-motion`, `:focus-visible`.
- `wwwroot/js/bff.js` (63 l.) : fetch same-origin + en-tête anti-CSRF pour connexion/inscription/déconnexion.
- `wwwroot/js/theme.js` (56 l.) : thème (init avant Blazor, pas de FOUC).

## 5. Écrans manquants (écart net, backend prêt)

| Écran | État API | État UI |
|---|---|---|
| **File de réservations (personnel)** | `GET /api/reservations` (PeutGererCatalogue) + `ReservationsApi.ListerAsync` ✅ | ❌ aucune page `/gestion/reservations` |
| **Mes avis (historique membre)** | `IAvisRepository.ParUtilisateurAsync` existe en domaine/application ; **aucun endpoint** `GET /api/avis/moi` | ❌ |
| **Tableau de bord membre (vue unifiée)** | toutes les API existent (emprunts, réservations, amendes, notifications, favoris) | ❌ composition absente (pages séparées) |
| **Recherche globale (header)** | `GET /api/livres?titre=…` ✅ | ❌ |
| **Statut système (admin)** | `/health/live`, `/health/ready` ✅ | ❌ non exposé |
| **Détail d'une entrée d'audit** | données dans l'entrée (details) | ⚠️ liste seule |

## 6. Couche motion (travail utilisateur concurrent — préservé)

| Élément | Détail |
|---|---|
| `wwwroot/js/motion.js` (515 l.) | GSAP + ScrollTrigger + Lenis, enhancement progressif : inactif si `prefers-reduced-motion` ou pointeur non précis, cleanups explicites |
| `wwwroot/lib/{gsap,lenis}/` (140 Ko) | bibliothèques vendored locales (aucun CDN) |
| Styles (+1 201 l. dans `app.css` → 3 243 l.) | hero aurora/parallax/boutons magnétiques, scroll-progress, fond ambiant |
| Pages touchées | `Accueil` (hero cinématique + stats), `MainLayout` (progress + ambient), `App.razor` (scripts + anti-FOUC `motion-enabled`) |
| Accessibilité | motion désactivé si `prefers-reduced-motion: reduce` — conforme à la cible WCAG |
| Licence | à documenter (Lenis MIT ; GSAP core licence standard) — voir R14 |
