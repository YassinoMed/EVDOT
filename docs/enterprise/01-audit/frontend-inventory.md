# Frontend Inventory — Phase 0

**Date:** 2026-12-12 · Source: `src/MediaLib.Web`, `src/MediaLib.Web.Client`

## 1. Hosting model

Blazor Web App, **Auto render mode**: `MediaLib.Web` (server) hosts `MediaLib.Web.Client` (WASM) — `AddInteractiveServerComponents()` + `AddInteractiveWebAssemblyComponents()` + `AddAdditionalAssemblies(Web.Client)` (`Web/Program.cs`). `Web.Client` references **only `MediaLib.Shared`** (enforced by ArchTests) — never Api/Infrastructure/Domain/EF. ✅ repo rule 1.

## 2. Authentication flow (BFF)

- Server-side session: `POST /bff/login` → API tokens stored in memory (`BffSessionService`), browser gets `__Host-medialib-session` cookie (`HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/`).
- CSRF: antiforgery cookie `__Host-medialib-csrf` + header `RequestVerificationToken` (`AddAntiforgery` in `Web/Program.cs`); `GET /bff/csrf` endpoint issues the token.
- All `/api/{**path}` calls go through `BffProxy`, which injects `Authorization: Bearer …` from the session and strips hop-by-hop/`Set-Cookie` headers.
- Client transports: `ServerBffTransport` (server-side direct) and `BrowserBffTransport`/`BffBrowserClient` (WASM, via `/api` proxy through the BFF). Typed API clients: `LivresApi`, `AuteursApi`, `CategoriesApi`, `EmpruntsApi`, `ReservationsApi`, `NotificationsApi`, `AmendesApi`, `FavorisApi`, `AvisApi`, `ExemplairesApi`, `StatistiquesApi`, `AdminApi`, `AuthApi`, `CompteApi`, `JournalAuditApi`, `MaintenanceApi` (+ interfaces).
- Auth state: `RevalidatingServerAuthenticationStateProvider` (server), `PersistentAuthenticationStateProvider` (WASM); `RedirectToLogin.razor`; `ApiValidation` helper.

## 3. Pages and routes (22)

| Route | Page | Audience |
|---|---|---|
| `/` | Accueil | public |
| `/catalogue`, `/livres/{Id}` | Catalogue, DetailLivre | public |
| `/connexion`, `/inscription`, `/not-found` | auth pages | public |
| `/emprunts/mes-emprunts`, `/reservations`, `/favoris`, `/amendes`, `/notifications` | MesEmprunts, MesReservations, MesFavoris, MesAmendes, Notifications | member |
| `/profil/securite`, `/profil/statistiques` | 2FA/password, personal stats | member |
| `/gestion/tableau-de-bord`, `/gestion/livres`, `/gestion/auteurs`, `/gestion/categories`, `/gestion/avis`, `/gestion/emprunts`, `/gestion/inventaire`, `/gestion/import` | librarian workspace | Bibliothecaire/Admin |
| `/admin/utilisateurs`, `/admin/audit`, `/admin/maintenance` | Administration, JournalAudit, Maintenance | Admin |

Shared components: `MainLayout`, `NavMenu`, `ConfirmationModal`, `NotificationBell`, `Pagination`, `Skeleton`, `ThemeToggle`, `UserMenu`. Form models under `Models/`.

## 4. Design system (current state)

- Single stylesheet `wwwroot/css/app.css` (3,154 lines) with CSS custom properties under `:root`: palette (`--md-color-*`), radii, shadows, transitions, sidebar width; **dark theme** via `:root[data-theme="dark"]` toggled by `ThemeToggle` (persisted in DOM/localStorage — covered by a gated E2E test).
- Light/dark only; no system-preference auto mode detected yet (verify in Phase 2).
- Responsive: sidebar layout; media queries present (details to verify in Phase 2 against mobile→desktop breakpoints).
- Accessibility: semantic Razor markup; ARIA usage partial (e.g., modal `ConfirmationModal` tested in bUnit); no systematic WCAG 2.2 AA audit performed yet — **Phase 2 deliverable**.

## 5. Frontend tests

- `MediaLib.Web.Tests` (bUnit): 2 tests on `ConfirmationModal` (open/close rendering).
- `MediaLib.E2E` (Playwright, gated by `E2E_BASE_URL`): 3 nominal journeys — accueil/catalogue accessibles, connexion membre → espace perso, thème persiste dans le DOM. All **skipped** in this environment (no running server).
