# Audit frontend MediaLib — Phase 0 (lecture seule)

- **Date** : 2026-12-12
- **Branche** : `main` · **HEAD** : `09a9eba` (« chore(e1): consolidation config build/CI… »)
- **Portée** : `src/MediaLib.Web.Client` (Blazor WASM), `src/MediaLib.Web` (hôte + BFF), interfaces partagées `src/MediaLib.Shared`
- **Règle** : audit 100 % lecture seule. Aucun fichier source modifié, aucun commit, aucun push.

## 1. État Git initial (protégé)

| Élément | Constat |
|---|---|
| Branche | `main` |
| HEAD | `09a9eba` |
| Modifications locales | `M .DS_Store` (fichier macOS, ignoré fonctionnellement) |
| Fichiers non suivis | aucun |
| Remote | aucun (aucun push possible ni prévu — règle 2.2) |
| Travail utilisateur préservé | oui — aucune opération reset/clean/restore effectuée |

## 2. Solution et hébergement

- 13 projets (7 src + 6 tests) — `MediaLib.slnx`.
- Hébergement : **Blazor Web App Auto** — hôte `src/MediaLib.Web` (SSR + InteractiveServer) et client WASM `src/MediaLib.Web.Client`. 23/23 pages en `@rendermode InteractiveAuto`.
- Dépendance frontend : **aucune bibliothèque UI tierce** (Tailwind/MudBlazor/etc. absents). CSS maison `app.css` (2 048 lignes), JS maison (`bff.js` 63 l., `theme.js` 56 l.).
- CPM strict : `Directory.Packages.props`. Front n'utilise que des packages framework (`Microsoft.AspNetCore.Components.WebAssembly`, `Authorization`).

## 3. Routes relevées (24)

| Zone | Routes |
|---|---|
| Public | `/`, `/catalogue`, `/livres/{id:int}`, `/connexion`, `/inscription`, `/not-found` |
| Membre (`PeutEmprunter`) | `/emprunts/mes-emprunts`, `/reservations`, `/favoris`, `/amendes`, `/notifications`, `/profil/statistiques` |
| Membre (auth.) | `/profil/securite` |
| Personnel (`PeutGererCatalogue`) | `/gestion/tableau-de-bord`, `/gestion/livres`, `/gestion/inventaire`, `/gestion/auteurs`, `/gestion/categories`, `/gestion/emprunts`, `/gestion/avis`, `/gestion/import` |
| Admin (`EstAdmin`) | `/admin/utilisateurs`, `/admin/audit`, `/admin/maintenance` |

Guards : `[Authorize(Policy = …)]` sur chaque page protégée + `AuthorizeRouteView` (App.razor) + `FallbackPolicy` JWT côté API + proxy BFF. La navigation (`NavMenu.razor`) masque par rôle mais **la sécurité ne repose pas dessus** (double contrôle serveur confirmé).

## 4. Coquille applicative

| Élément | État | Preuve |
|---|---|---|
| Layout principal | ✅ `MainLayout.razor` (skip-link, topbar, sidebar) | — |
| Sidebar responsive | ✅ drawer mobile + backdrop (`NavMenu.razor`) | — |
| Menu utilisateur | ✅ `Components/UserMenu.razor` (déconnexion via BFF) | — |
| Cloche notifications | ✅ `NotificationBell.razor` (badge non-lues, rafraîchie à la navigation) | ⚠️ pas de polling périodique |
| Bascule de thème | ✅ `ThemeToggle.razor` + `js/theme.js` (localStorage, `prefers-color-scheme`, anti-flash via script dans `App.razor`) | — |
| Recherche globale (header) | ❌ absente (la recherche vit dans `/catalogue` uniquement) | — |
| Fil d'Ariane | ⚠️ uniquement sur `DetailLivre.razor` (artisanal) | — |
| États chargement/vide/erreur | ✅ motifs cohérents (`.page-loading`, `.state-panel`, `Skeleton`) | — |
| Confirmation destructive | ✅ `ConfirmationModal.razor` (dialog, focus, aria) | — |
| Toasts | ❌ absents — retours inline (`.alert`) uniquement | — |
| Pagination réutilisable | ⚠️ `Components/Pagination.razor` utilisé par Catalogue ; SuiviEmprunts et JournalAudit réimplémentent leur propre pagination | duplication à consolider |

## 5. Clients API

- 19 fichiers dans `Web.Client/Api/` ; transport abstrait `IBffTransport` (navigateur : CSRF automatique via `BrowserBffTransport` ; serveur : `ServerBffTransport` avec jetons côté serveur).
- Clients typés : Livres (+ couverture + import), Auteurs, Catégories, Emprunts (+ prolongation), Réservations, Notifications, Amendes, Favoris, Avis, Exemplaires, Statistiques, Compte (2FA/mdp), JournalAudit, Maintenance, Admin, Auth, BffBrowserClient.
- Gestion d'erreur : `ApiException` normalise les ProblemDetails (title/detail/errors/**code**) — bon point, utilisé partout.
- ⚠️ `IEspaceApi.cs` regroupe 10 interfaces + implémentations dans un seul fichier (incohérence de convention avec le reste).

## 6. Base de tests

| Suite | Contenu | État au 2026-12-12 |
|---|---|---|
| `MediaLib.Domain.Tests` | 13 tests règles R1-R8, ISBN | ✅ verts |
| `MediaLib.Application.Tests` | 15 tests services (+ fakes) | ✅ verts |
| `MediaLib.ArchTests` | 11 tests frontières (client Web sans dépendance Api/EF…) | ✅ verts |
| `MediaLib.Api.IntegrationTests` | 1 test bootstrap SQLite (seed 30 livres, readiness) | ✅ vert |
| `MediaLib.Web.Tests` | 2 tests bUnit (ConfirmationModal) | ✅ verts |
| `MediaLib.E2E` | 3 scénarios Playwright gated `E2E_BASE_URL` | ⏸️ Skipped sans environnement |

**Baseline exécutée pendant l'audit** : `dotnet build -warnaserror` → 0 erreur/0 warning ; `dotnet test` → **42 verts, 3 ignorés, 0 échec**. Aucun échec préexistant.

## 7. Accessibilité (constat statique)

Présent : skip-link, `:focus-visible` global, `aria-live` sur chargements/succès, `role="status"/"alert"`, tableaux avec `caption`/`scope`, labels de formulaires, `aria-pressed` sur la bascule de thème, `prefers-reduced-motion`, textes sur badges de statut (statut jamais porté par la couleur seule).
À instrumenter : contraste thème sombre (à mesurer), cibles tactiles, navigation clavier du drawer, audit axe/Playwright.

## 8. Sécurité (constat statique — détail dans `security-audit.md`)

Cookie BFF `HttpOnly + Secure + SameSite=Strict + Path=/` ; antiforgery obligatoire sur toute mutation proxifiée ; **aucun** `localStorage` de jeton (grep négatif) ; **aucun** `MarkupString` (XSS par injection HTML : absent) ; upload limité côté client ET signature serveur ; erreurs ProblemDetails sans fuite. Endpoints auth BFF explicitement 404 via le proxy (pas de contournement).

## 9. Points faibles / dette identifiée (synthèse)

1. Duplication : pagination (3 implémentations), badges de statut (6 pages), rendu de couverture (3 pages).
2. Absences shell : recherche globale, fil d'Ariane partagé, toasts, polling de la cloche.
3. Incohérences : `IEspaceApi.cs` monolithique ; `Pagination` en `<a href="#">` (clavier/SEO) ; `Web/appsettings.json` contient une config de base inutilisée par le projet Web.
4. Aucune annulation de requêtes (`CancellationToken` absent des pages) ; recherche sans debounce (soumission formulaire, acceptable mais améliorable).
5. bUnit quasi vide (2 tests) ; E2E gated non exécutés en continu.
6. Voir `frontend-inventory.md` § 5 pour les écrans manquants (file réservations personnel, « mes avis », tableau de bord membre).

## 10. Composants/et fichiers « inutilisés ou morts » (avec preuve)

| Élément | Preuve | Décision |
|---|---|---|
| `src/MediaLib.Web/appsettings.json` → `ConnectionStrings`, `Database`, `Jwt`, `Seed` | `MediaLib.Web.csproj` ne référence ni Infrastructure ni Api ; `Web/Program.cs` n'utilise que `Bff__ApiBaseUrl` | config morte — nettoyage en phase shell (aucune suppression à l'aveugle) |
| `src/MediaLib.Web.Client/Models/ConnexionFormModel.ToRequest()` | utilisé par `Connexion.razor` | conservé |
| Aucun composant orphelin détecté | `grep` d'usage par composant (6 composants, tous référencés) | — |

## 11. Travail utilisateur concurrent (constaté PENDANT l'audit)

Des modifications **non commitées** sont apparues dans l'arbre de travail entre le début et la clôture de l'audit. Elles sont **préservées** et intégrées au diagnostic :

| Fichier | Nature (lecture du diff) |
|---|---|
| `wwwroot/js/motion.js` (nouveau, 515 l.) | couche motion progressive : GSAP/ScrollTrigger/Lenis, garde `prefers-reduced-motion` + pointer fin, cleanups |
| `wwwroot/lib/{gsap,lenis}/` (nouveau, 140 Ko) | bibliothèques **vendored localement** (aucun CDN) |
| `wwwroot/css/app.css` (+1 201 l. → 3 243 l.) | styles motion (hero aurora, parallax, magnétique, scroll-progress, ambient) |
| `Pages/Accueil.razor` (+87) | hero cinématique (`data-motion-hero`, stats) |
| `MainLayout.razor`, `NavMenu.razor`, `App.razor` | scroll-progress, fond ambiant, scripts motion, classe `motion-enabled` anti-FOUC |
| `launch-frontend.sh` (+33) | lancement ajusté |
| `src/MediaLib.Api/medialib.db` (binaire) + `-shm`/`-wal` | artefacts d'exécution de l'application — **à ne pas nettoyer** |

**Re-validation de baseline AVEC ce travail** : `dotnet build -warnaserror` → 0/0 ; `dotnet test` → toutes suites vertes, 0 échec. Le travail utilisateur est fonctionnel et compatible.

**Implication pour le plan** : les vagues V1 (tokens/shell) et V2 (Accueil) doivent **s'aligner sur** la couche motion existante (réutiliser `data-motion-*`, tokens déjà enrichis) et jamais la réécrire. Voir `risk-register.md` R13.

---
*Fin de l'audit Phase 0. Gate G1 : établie sur preuves ci-dessus (deux baselines vertes).*
