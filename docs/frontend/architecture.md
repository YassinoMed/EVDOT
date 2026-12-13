# Architecture cible frontend

## 1. Principes (inchangés)

- **Clean Architecture conservée** : `Domain → Application → Infrastructure → Api/Web`. Le client Blazor ne référence que `MediaLib.Shared` (testé par ArchTests).
- **BFF obligatoire** : aucune mutation directe navigateur→API ; jetons uniquement côté serveur ; CSRF sur toute mutation.
- **`Resultat<T>` / ProblemDetails** comme unique flux d'erreurs ; aucun try/catch métier en UI.
- Aucune logique métier en Razor : l'UI orchestre des clients typés déjà validés côté Application.

## 2. Structure cible `MediaLib.Web.Client`

```
Web.Client/
├── Api/               # clients typés (1 interface par fichier — IEspaceApi à éclater)
├── Auth/              # état d'authentification, validation
├── Components/        # bibliothèque partagée (voir §4)
├── Layouts/           # MainLayout (+ Header, Sidebar extraits)
├── Models/            # EditForm models
├── Pages/             # routage uniquement (composition)
├── Services/          # ToastService, BreadcrumbService (léger, scoped)
└── wwwroot/{css,js}   # tokens + 2 modules JS
```

## 3. Décisions d'architecture (phase de modernisation)

| # | Décision | Justification | Alternative écartée |
|---|---|---|---|
| A1 | Design tokens centralisés dans `:root` (CSS custom properties) + thème `data-theme` | déjà en place, extensibles, zéro dépendance | Tailwind (dépendance non justifiée, règle AGENTS 8) |
| A2 | Bibliothèque de composants maison **minimale** : uniquement les motifs répétés (statuts, couverture, pagination, page-header, toasts) | duplication réelle constatée (6 pages badges, 3 pages couverture, 3 paginations) | bibliothèque de 20 composants « App* » (sur-abstraction) |
| A3 | `ToastService` scoped + conteneur dans `MainLayout` | retours utilisateur transverses ; remplace progressivement les alertes inline après action | librairie JS tierce |
| A4 | Dashboard membre = page de composition qui agrège des **sections réutilisables** (chaque section appelle son API) | aucune nouvelle API requise | endpoint « agrégat » dédié (non nécessaire, N+1 contrôlé côté client) |
| A5 | File de réservations personnel = nouvelle page consommant `ReservationsApi.ListerAsync` | client déjà prêt | — |
| A6 | « Mes avis » : **ajout d'un endpoint** `GET /api/avis/moi` (Application → Api) + page membre | API manquante identifiée ; changement contractuel minime, rétrocompatible | fake UI interdit |
| A7 | Pagination unique : `Pagination` refondu (`<button>`, bornes/ellipses, aria) et adopté par SuiviEmprunts + JournalAudit | dupliquée 3× | 3 implémentations (statu quo inacceptable) |
| A8 | Cloche : polling léger (2 min) via `PeriodicTimer` + refresh sur navigation, `IAsyncDisposable` | exigence « unread count » | SignalR (hors scope) |
| A9 | Recherche globale = composant header avec debounce 300 ms pointant sur `/catalogue?titre=…` | réutilise FTS5 existant | moteur de recherche dédié |
| A10 | Images : `loading="lazy"` + `width/height` intrinsèques sur toutes les couvertures | perf CLS | CDN (hors scope) |
| A11 | `CancellationToken` propagé aux appels clients via `OperationCanceledTokenSource` lié au cycle de vie de la page | exigence perf/robustesse | — |
| A12 | Motion cinématique en **amélioration progressive** : GSAP 3.13.0 + ScrollTrigger + Lenis 1.3.15 vendored dans `wwwroot/lib`, chargés avant `js/motion.js` | direction produit demandée ; zéro appel CDN, fonctionne offline, contenu visible sans JS et avec `prefers-reduced-motion` | CSS + IntersectionObserver seuls (pas de séquencement ni smooth scroll) — exception à la règle AGENTS 8 documentée dans l'ADR 0013 |

## 4. Composants partagés retenus (création en Phase 8)

`StatusBadge` (Emprunt/Réservation/Amende — 1 composant paramétré), `BookCover`, `PageHeader` (titre, sous-titre, actions, fil d'Ariane optionnel), `Pagination` (refondu), `AppModal` (généralise ConfirmationModal), `ToastContainer`+`ToastService`, `SearchBar` (debounce), `EmptyState`/`ErrorState` (motifs déjà CSS → composants), `SectionCard` (dashboard).

Ne pas créer : AppButton/AppInput/AppSelect/AppTextarea (le design system CSS + EditForm couvrent déjà, composants à usage unique interdits).

## 5. Impact backend autorisé (minime)

- **Un seul endpoint** à ajouter : `GET /api/avis/moi` (Application : méthode sur `IAvisService` ; Api : route `RequireAuthorization(PeutEmprunter)`).
- Une règle serveur de protection admin (S2) à **vérifier puis corriger** dans `AdminService` si absente.
- Rien d'autre : aucune migration, aucun changement de schéma, aucun contrat cassé.

## 6. Non-régressions garanties

- Chaque phase : `dotnet build -warnaserror` + `dotnet test` + `dotnet format --verify-no-changes`.
- Smoke BFF après chaque phase UI (login 3 rôles, 403, pages clés).
- E2E gated exécutés en fin de chantier avec environnement démarré.
