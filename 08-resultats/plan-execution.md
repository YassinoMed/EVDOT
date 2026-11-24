# Plan d'exécution — MediaLib
Date : 2026-11-24
Source : `07-dev/backlog.md`, `01-plans/00-plan-maitre.md`, `02-architecture/`, `03-decisions/`

## Méthode

Chaque story suit la LOOP obligatoire (Steps A→M). Ordre : dépendances respectées, une story à la fois, commit atomique par story, pas de push.

---

## PHASE 0 — FONDATIONS (Gate 0)

### E0-1 — Solution + projets + références + CPM
| Champ | Valeur |
|---|---|
| ID | E0-1 |
| Epic | E0 |
| Prérequis | .NET 10 SDK installé, `git init` |
| Fichiers à créer | `MediaLib.sln`, `src/MediaLib.Domain/*.csproj`, `src/MediaLib.Application/*.csproj`, `src/MediaLib.Infrastructure/*.csproj`, `src/MediaLib.Shared/*.csproj`, `src/MediaLib.Api/*.csproj`, `src/MediaLib.Web/*.csproj`, `src/MediaLib.Web.Client/*.csproj`, `tests/MediaLib.Domain.Tests/*.csproj`, `tests/MediaLib.Application.Tests/*.csproj`, `tests/MediaLib.Api.IntegrationTests/*.csproj`, `tests/MediaLib.ArchTests/*.csproj`, `tests/MediaLib.Web.Tests/*.csproj`, `tests/MediaLib.E2E/*.csproj`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `global.json` |
| Dépendances | Aucune |
| Risque | SDK .NET 10 manrant |
| Critères | `dotnet build` réussi, références conformes au schéma d'architecture, CPM opérationnel |
| Tests | Build strict (`-warnaserror`) |
| Documentation | `07-dev/commandes.md` appliqué |
| Gate | Gate 0 |

### E0-2 — Analyzers, `.editorconfig`, `global.json`
| Champ | Valeur |
|---|---|
| ID | E0-2 |
| Epic | E0 |
| Prérequis | E0-1 |
| Fichiers | `.editorconfig`, `global.json` (verrou SDK .NET 10) |
| Dépendances | E0-1 |
| Risque | Aucune |
| Critères | `dotnet build -warnaserror` vert, format vérifiable |
| Tests | Build strict |
| Documentation | N/A |
| Gate | Gate 0 |

### E0-3 — Docker Compose DB + secrets
| Champ | Valeur |
|---|---|
| ID | E0-3 |
| Epic | E0 |
| Prérequis | E0-1, Docker disponible |
| Fichiers | `docker-compose.yml` (SQL Server), `src/MediaLib.Api/Properties/launchSettings.json` (optionnel), secrets user-secrets |
| Dépendances | E0-1 |
| Risque | Docker non disponible sur certaines machines |
| Critères | Conteneur SQL Server démarré, connexion testée, aucun secret en clair |
| Tests | Connexion DB testée (script de smoke) |
| Documentation | `07-dev/commandes.md` (secrets) |
| Gate | Gate 0 |

### E0-4 — Tests d'architecture
| Champ | Valeur |
|---|---|
| ID | E0-4 |
| Epic | E0 |
| Prérequis | E0-1, E0-2 |
| Fichiers | `tests/MediaLib.ArchTests/*.cs` (NetArchTest rules) |
| Dépendances | E0-1, E0-2 |
| Risque | Aucune |
| Critères | 5 règles de `04-regles/tests-architecture.md` codées et vertes |
| Tests | Tests d'architecture (NetArchTest) |
| Documentation | Règles documentées dans le code |
| Gate | Gate 0 |

---

## PHASE 1 — API & DONNÉES (Gate 1)

### E1-1 — Entités + invariants (R2, R3, R6, R7)
| Champ | Valeur |
|---|---|
| ID | E1-1 |
| Epic | E1 |
| Prérequis | E0-4 |
| Fichiers | `src/MediaLib.Domain/Entities/Livre.cs`, `Auteur.cs`, `Categorie.cs`, `Emprunt.cs`, `Utilisateur.cs`, `RefreshToken.cs`, `ValueObjects/Isbn.cs`, `Errors/*.cs`, `Result<T>.cs` |
| Dépendances | E0-4 |
| Risque | Modélisation incomplète |
| Critères | Invariants R1–R8 portés par le domaine, un test unitaire par règle |
| Tests | `tests/MediaLib.Domain.Tests/` — invariants R1–R8 (100 % des règles nommées) |
| Documentation | `02-architecture/02-modele-domaine.md` respecté |
| Gate | Gate 1 |

### E1-2 — `AppDbContext`, configs, index unique ISBN, FK Restrict
| Champ | Valeur |
|---|---|
| ID | E1-2 |
| Epic | E1 |
| Prérequis | E1-1 |
| Fichiers | `src/MediaLib.Infrastructure/Data/AppDbContext.cs`, `Configurations/*Configuration.cs`, `Migrations/` |
| Dépendances | E1-1 |
| Risque | Mauvaise configuration EF (cascade delete, index manquant) |
| Critères | `IEntityTypeConfiguration` pour chaque entité, index unique ISBN, FK Restrict, `RowVersion` sur Livre, `AsNoTracking` en lecture |
| Tests | `tests/MediaLib.Api.IntegrationTests/` — contrainte ISBN unique, FK Restrict |
| Documentation | Migrations script relu |
| Gate | Gate 1 |

### E1-3 — Migration initiale + seed (10/5/30/3 comptes)
| Champ | Valeur |
|---|---|
| ID | E1-3 |
| Epic | E1 |
| Prérequis | E1-2 |
| Fichiers | `src/MediaLib.Infrastructure/Data/SeedData.cs`, migration `InitialCreate` |
| Dépendances | E1-2 |
| Risque | Seed non déterministe |
| Critères | 10 auteurs, 5 catégories, 30 livres, 3 comptes (membre, biblio, admin), idempotent, valeurs fixes |
| Tests | Test de comptage (intégration) |
| Documentation | `07-dev/seed-spec.md` respecté |
| Gate | Gate 1 |

### E1-4 — Erreurs métier + `Result<T>` + `IExceptionHandler` ProblemDetails
| Champ | Valeur |
|---|---|
| ID | E1-4 |
| Epic | E1 |
| Prérequis | E1-1 |
| Fichiers | `src/MediaLib.Application/Result<T>.cs`, `src/MediaLib.Application/Errors/*.cs`, `src/MediaLib.Api/Infrastructure/ErrorHandling/` |
| Dépendances | E1-1 |
| Risque | Format ProblemDetails non conforme |
| Critères | `Result<T>` pour refus métier, `ProblemDetails` RFC 9457, codes HTTP : 200, 201, 204, 400, 401, 403, 404, 409, 429 |
| Tests | Test de format ProblemDetails |
| Documentation | `02-architecture/03-contrat-api.md` respecté |
| Gate | Gate 1 |

---

### E2-1 — `GET /api/livres` (pagination, recherche, filtre, tri)
| Champ | Valeur |
|---|---|
| ID | E2-1 |
| Epic | E2 |
| Prérequis | E1-4 |
| Fichiers | `src/MediaLib.Api/Features/Livres/ListerLivres.cs`, `src/MediaLib.Application/ILivreService.cs` (+ impl) |
| Dépendances | E1-4 |
| Risque | Projection incorrecte, tri non maîtrisé |
| Critères | Pagination `?page=&taille=`, recherche titre/auteur, filtre catégorie, tri autorisé, `PagedResult<T>` |
| Tests | Tests API (WebApplicationFactory) — succès, validation 400, anonymement autorisé |
| Documentation | OpenAPI mis à jour |
| Gate | Gate 1 |

### E2-2 — `GET /api/livres/{id}`
| Champ | Valeur |
|---|---|
| ID | E2-2 |
| Epic | E2 |
| Prérequis | E2-1 |
| Fichiers | `src/MediaLib.Api/Features/Livres/ObtenirLivre.cs` |
| Dépendances | E2-1 |
| Risque | 404 manquant |
| Critères | 200 + `LivreDetail`, 404 si absent, anonyme autorisé |
| Tests | Tests API — 200, 404 |
| Documentation | OpenAPI |
| Gate | Gate 1 |

### E2-3 — CRUD livres (201+Location, 204, 409 ISBN)
| Champ | Valeur |
|---|---|
| ID | E2-3 |
| Epic | E2 |
| Prérequis | E2-2 |
| Fichiers | `src/MediaLib.Api/Features/Livres/CreerLivre.cs`, `ModifierLivre.cs`, `SupprimerLivre.cs` |
| Dépendances | E2-2, E1-5 (R5) |
| Risque | ISBN dupliqué non détecté |
| Critères | POST 201+Location, PUT 204, DELETE 204, 409 ISBN dupliqué, 404 si absent, politique `PeutGererCatalogue` |
| Tests | Tests API — tous codes, matrice autorisation |
| Documentation | OpenAPI snapshot |
| Gate | Gate 1 |

### E2-4 — CRUD auteurs & catégories (R5 → 409)
| Champ | Valeur |
|---|---|
| ID | E2-4 |
| Epic | E2 |
| Prérequis | E2-3 |
| Fichiers | `src/MediaLib.Api/Features/Auteurs/`, `src/MediaLib.Api/Features/Categories/` |
| Dépendances | E2-3 |
| Risque | Suppression avec livres liés non bloquée |
| Critères | CRUD complet, 409 si auteur/catégorie liée à un livre (FK Restrict + vérification explicite), lecture anonyme, écriture `PeutGererCatalogue` |
| Tests | Tests API — 409 si lié, matrice |
| Documentation | OpenAPI |
| Gate | Gate 1 |

### E2-5 — OpenAPI + Scalar, snapshot
| Champ | Valeur |
|---|---|
| ID | E2-5 |
| Epic | E2 |
| Prérequis | E2-4 |
| Fichiers | `src/MediaLib.Api/Program.cs` (OpenAPI config), `08-resultats/openapi.snapshot.json` |
| Dépendances | E2-4 |
| Risque | Dérive OpenAPI vs DTO |
| Critères | `Microsoft.AspNetCore.OpenApi`, Scalar UI, `WithName`/`WithSummary`/`WithTags` sur tous endpoints, snapshot versionné |
| Tests | Test de snapshot OpenAPI |
| Documentation | `08-resultats/openapi.snapshot.json` |
| Gate | Gate 1 |

---

### E3-1 — `POST /api/emprunts` (R1, R2, R3) + concurrence
| Champ | Valeur |
|---|---|
| ID | E3-1 |
| Epic | E3 |
| Prérequis | E1-4, E2-2 |
| Fichiers | `src/MediaLib.Api/Features/Emprunts/CreerEmprunt.cs`, `src/MediaLib.Application/IEmpruntService.cs` (+ impl avec transaction) |
| Dépendances | E1-4, E2-2 |
| Risque | Double emprunt (concurrence) |
| Critères | R1 (≤5 emprunts/en cours), R2 (NombreDisponibles > 0), R3 (DateRetourPrevue = +21j), transaction, `RowVersion`, 1 retry puis 409, exactement 1 succès sur N parallèles (1 exemplaire) |
| Tests | Test de concurrence (N tâches parallèles), tests unitaires R1/R2/R3 |
| Documentation | `02-architecture/02-modele-domaine.md` concurrence |
| Gate | Gate 1 |

### E3-2 — `GET /api/emprunts/moi`
| Champ | Valeur |
|---|---|
| ID | E3-2 |
| Epic | E3 |
| Prérequis | E3-1, E4-4 (JwtBearer) |
| Fichiers | `src/MediaLib.Api/Features/Emprunts/ListerMesEmprunts.cs` |
| Dépendances | E3-1, E4-4 |
| Risque | `sub` du jeton non utilisé |
| Critères | Utilisateur dérivé du jeton (`sub`), pas d'ID dans le corps, politique `PeutEmprunter` |
| Tests | Tests API — 200, 401, contrôle de propriété |
| Documentation | OpenAPI |
| Gate | Gate 1 |

### E3-3 — `POST /api/emprunts/{id}/retour` (R7)
| Champ | Valeur |
|---|---|
| ID | E3-3 |
| Epic | E3 |
| Prérequis | E3-2 |
| Fichiers | `src/MediaLib.Api/Features/Emprunts/RetournerLivre.cs` |
| Dépendances | E3-2 |
| Risque | Retour double non détecté |
| Critères | 204 si succès, 409 si déjà rendu, `DateRetourEffective` set, `NombreDisponibles` incrémenté, politique `PeutGererCatalogue` |
| Tests | Tests API — 204, 409, 401, 403 |
| Documentation | OpenAPI |
| Gate | Gate 1 |

### E3-4 — `GET /api/emprunts?enRetard=true` (R8)
| Champ | Valeur |
|---|---|
| ID | E3-4 |
| Epic | E3 |
| Prérequis | E3-3 |
| Fichiers | `src/MediaLib.Api/Features/Emprunts/ListerEmpruntsEnRetard.cs` |
| Dépendances | E3-3 |
| Risque | `DateTime.UtcNow` utilisé au lieu de `TimeProvider` |
| Critères | `TimeProvider` injecté, non rendu + `DateRetourPrevue < now`, politique `PeutGererCatalogue` |
| Tests | Tests API — 200, 401, 403 |
| Documentation | OpenAPI |
| Gate | Gate 1 |

---

## PHASE 2 — AUTH (Gate 2)

### E4-1 — Identity + rôles + politique mot de passe + lockout
| Champ | Valeur |
|---|---|
| ID | E4-1 |
| Epic | E4 |
| Prérequis | E1-2 |
| Fichiers | `src/MediaLib.Infrastructure/Identity/`, `Program.cs` (Identity config) |
| Dépendances | E1-2 |
| Risque | Politiques de mot de passe trop faibles |
| Critères | Mot de passe 8+ car., majuscule, chiffre ; lockout 5 échecs / 15 min ; rôles Membre, Bibliothecaire, Admin |
| Tests | Tests d'intégration Identity |
| Documentation | `02-architecture/04-securite.md` |
| Gate | Gate 2 |

### E4-2 — Inscription / connexion / moi
| Champ | Valeur |
|---|---|
| ID | E4-2 |
| Epic | E4 |
| Prérequis | E4-1 |
| Fichiers | `src/MediaLib.Api/Features/Auth/Inscription.cs`, `Connexion.cs`, `Moi.cs` |
| Dépendances | E4-1 |
| Risque | Révélation si email existe |
| Critères | Inscription 201, 409 si email existe ; Connexion 200 + tokens, 401 générique, 423 verrouillé ; `Moi` 200 + profil, 401 |
| Tests | Tests API — tous codes, messages génériques |
| Documentation | OpenAPI |
| Gate | Gate 2 |

### E4-3 — Refresh rotatif + déconnexion (ADR 0004)
| Champ | Valeur |
|---|---|
| ID | E4-3 |
| Epic | E4 |
| Prérequis | E4-2 |
| Fichiers | `src/MediaLib.Api/Features/Auth/Refresh.cs`, `Deconnexion.cs`, `src/MediaLib.Infrastructure/RefreshTokenStore.cs` |
| Dépendances | E4-2 |
| Risque | Refresh token non haché, non rotatif |
| Critères | Refresh opaque 256 bits haché (SHA-256), rotatif, famille, détection réutilisation → révocation famille, déconnexion révoque tokens |
| Tests | Rotation, réutilisation ⇒ famille révoquée, expiration, déconnexion |
| Documentation | `08-resultats/justification-stockage-jeton.md` |
| Gate | Gate 2 |

### E4-4 — JwtBearer strict + politiques + application sur endpoints
| Champ | Valeur |
|---|---|
| ID | E4-4 |
| Epic | E4 |
| Prérequis | E4-3 |
| Fichiers | `src/MediaLib.Api/Program.cs` (JwtBearer, politiques) |
| Dépendances | E4-3 |
| Risque | ClockSkew trop large, algorithme non verrouillé |
| Critères | JWT HS256 ≥ 256 bits, 15 min, claims `sub`/`email`/`role`/`jti`, validation issuer/audience/signature/lifetime, ClockSkew ≤ 30s, politiques `PeutEmprunter`/`PeutGererCatalogue`/`EstAdmin`, `FallbackPolicy` = authentifié |
| Tests | Tests de matrice rôle × endpoint (100 %) |
| Documentation | `02-architecture/04-securite.md` |
| Gate | Gate 2 |

### E4-5 — Contrôle de propriété des emprunts
| Champ | Valeur |
|---|---|
| ID | E4-5 |
| Epic | E4 |
| Prérequis | E4-4 |
| Fichiers | `src/MediaLib.Application/IEmpruntService.cs` (contrôle propriété) |
| Dépendances | E4-4 |
| Risque | Accès aux emprunts d'autrui |
| Critères | 404 pour ressources d'autrui (jamais 403 pour ne pas révéler), contrôle dans le service pas seulement UI |
| Tests | Tests négatifs — ressource d'autrui → 404 |
| Documentation | `02-architecture/04-securite.md` |
| Gate | Gate 2 |

### E4-6 — Rate limiting `/api/auth/*`
| Champ | Valeur |
|---|---|
| ID | E4-6 |
| Epic | E4 |
| Prérequis | E4-2 |
| Fichiers | `src/MediaLib.Api/Infrastructure/RateLimiting/` |
| Dépendances | E4-2 |
| Risque | Brute-force connexion |
| Critères | Fenêtre glissante 10 req/min/IP, 429 + `Retry-After`, `ForwardedHeaders` configuré |
| Tests | Test 429 après dépassement |
| Documentation | `02-architecture/04-securite.md` |
| Gate | Gate 2 |

### E4-7 — Admin utilisateurs (liste, rôle, désactivation)
| Champ | Valeur |
|---|---|
| ID | E4-7 |
| Epic | E4 |
| Prérequis | E4-4 |
| Fichiers | `src/MediaLib.Api/Features/Admin/Utilisateurs.cs` |
| Dépendances | E4-4, ADR 0010 |
| Risque | Auto-attribution de rôle |
| Critères | Politique `EstAdmin`, liste utilisateurs, changement de rôle, désactivation (révoke refresh + refuse connexion) |
| Tests | Tests API — 200/204, 401, 403, 404 |
| Documentation | ADR 0010 à accepter/rejeter avant implémentation |
| Gate | Gate 2 |

### E4-8 — Matrice d'autorisation complète
| Champ | Valeur |
|---|---|
| ID | E4-8 |
| Epic | E4 |
| Prérequis | E4-4, E4-7 |
| Fichiers | `tests/MediaLib.Api.IntegrationTests/Auth/` |
| Dépendances | E4-4, E4-7 |
| Risque | Cas manquant dans la matrice |
| Critères | Toutes les cases rôle × endpoint testées, tests négatifs (sans jeton → 401, mauvais rôle → 403, ressource d'autrui → 404) |
| Tests | 100 % de la matrice |
| Documentation | `08-resultats/metriques.md` |
| Gate | Gate 2 |

---

## PHASE 3 — BLAZOR (Gate 3)

### E5-1 — Hôte + BFF (login/logout/user + proxy)
| Champ | Valeur |
|---|---|
| ID | E5-1 |
| Epic | E5 |
| Prérequis | E4-4, E2-5 (DTO figés) |
| Fichiers | `src/MediaLib.Web/Program.cs`, `src/MediaLib.Web/Bff/` (proxy `/api/*`), `src/MediaLib.Web.Client/Api/` (clients typés) |
| Dépendances | E4-4, E2-5 |
| Risque | Jeton exposé au navigateur |
| Critères | BFF proxy, cookie HttpOnly, pas de jeton dans les réponses au client, CORS inutile (same-origin) |
| Tests | Test : aucune réponse ne contient de jeton ; cookie HttpOnly/Secure/SameSite |
| Documentation | `02-architecture/05-frontend-blazor.md` |
| Gate | Gate 3 |

### E5-2 — `AuthenticationStateProvider` + `CascadingAuthenticationState` + redirection returnUrl
| Champ | Valeur |
|---|---|
| ID | E5-2 |
| Epic | E5 |
| Prérequis | E5-1 |
| Fichiers | `src/MediaLib.Web.Client/Auth/` |
| Dépendances | E5-1 |
| Risque | État d'auth non cohérent Server/WASM |
| Critères | `PersistentAuthenticationStateProvider` (WASM) + `ServerAuthenticationStateProvider`, `CascadingAuthenticationState` à la racine, `RedirectToLogin` avec `?returnUrl=` |
| Tests | bUnit — rendu par rôle, redirection |
| Documentation | `02-architecture/05-frontend-blazor.md` |
| Gate | Gate 3 |

### E5-3 — Layout + `NavMenu` par rôle
| Champ | Valeur |
|---|---|
| ID | E5-3 |
| Epic | E5 |
| Prérequis | E5-2 |
| Fichiers | `src/MediaLib.Web.Client/Components/Layout/`, `NavMenu.razor` |
| Dépendances | E5-2 |
| Risque | Menu affiché pour rôle non autorisé |
| Critères | `AuthorizeView Roles="..."`, layout homogène, navigation claire |
| Tests | bUnit — menu par rôle |
| Documentation | Captures d'écran |
| Gate | Gate 3 |

### E5-4 — Accueil, Catalogue, Détail
| Champ | Valeur |
|---|---|
| ID | E5-4 |
| Epic | E5 |
| Prérequis | E5-3, E2-5 |
| Fichiers | `src/MediaLib.Web.Client/Pages/Catalogue.razor`, `Detail.razor`, `Accueil.razor` |
| Dépendances | E5-3, E2-5 |
| Risque | États de chargement/vide/erreur manquants |
| Critères | Pagination, recherche, filtres, tri, états explicits, `EditForm` + validation, accessible (labels, focus) |
| Tests | bUnit — rendu, validation ; E2E point si parcours clé |
| Documentation | Captures d'écran |
| Gate | Gate 3 |

### E5-5 — Connexion / Inscription (`EditForm`)
| Champ | Valeur |
|---|---|
| ID | E5-5 |
| Epic | E5 |
| Prérequis | E5-3, E4-2 |
| Fichiers | `src/MediaLib.Web.Client/Pages/Login.razor`, `Inscription.razor` |
| Dépendances | E5-3, E4-2 |
| Risque | Erreurs serveur non mappées sur champs |
| Critères | `EditForm` + `DataAnnotationsValidator` + `ValidationSummary`, erreurs 400/409 mappées sur `ValidationMessageStore`, messages génériques |
| Tests | bUnit — validation, appel API simulé |
| Documentation | Captures d'écran |
| Gate | Gate 3 |

### E5-6 — Mes emprunts (alerte retard)
| Champ | Valeur |
|---|---|
| ID | E5-6 |
| Epic | E5 |
| Prérequis | E5-3, E3-2, E3-4 |
| Fichiers | `src/MediaLib.Web.Client/Pages/MesEmprunts.razor` |
| Dépendances | E5-3, E3-2, E3-4 |
| Risque | Alerte retard absente |
| Critères | Liste des emprunts de l'utilisateur connecté, alerte visuelle si en retard, bouton retour |
| Tests | bUnit — rendu par utilisateur, alerte retard |
| Documentation | Captures d'écran |
| Gate | Gate 3 |

### E5-7 — Gestion catalogue (CRUD + confirmation)
| Champ | Valeur |
|---|---|
| ID | E5-7 |
| Epic | E5 |
| Prérequis | E5-3, E2-3 |
| Fichiers | `src/MediaLib.Web.Client/Pages/Gestion/Livres.razor`, `Composants/Confirmation.razor` |
| Dépendances | E5-3, E2-3 |
| Risque | Suppression sans confirmation |
| Critères | CRUD livres via BFF, composant `Confirmation` modal obligatoire pour suppression, politique `PeutGererCatalogue` |
| Tests | bUnit — rendu par rôle, confirmation |
| Documentation | Captures d'écran |
| Gate | Gate 3 |

### E5-8 — Suivi emprunts (filtre retard, retour)
| Champ | Valeur |
|---|---|
| ID | E5-8 |
| Epic | E5 |
| Prérequis | E5-3, E3-3, E3-4 |
| Fichiers | `src/MediaLib.Web.Client/Pages/Gestion/Emprunts.razor` |
| Dépendances | E5-3, E3-3, E3-4 |
| Risque | Filtre retard non fonctionnel |
| Critères | Liste emprunts, filtre en retard, bouton retour, politique `PeutGererCatalogue` |
| Tests | bUnit — filtre, retour |
| Documentation | Captures d'écran |
| Gate | Gate 3 |

### E5-9 — Administration utilisateurs
| Champ | Valeur |
|---|---|
| ID | E5-9 |
| Epic | E5 |
| Prérequis | E5-3, E4-7 |
| Fichiers | `src/MediaLib.Web.Client/Pages/Admin/Utilisateurs.razor` |
| Dépendances | E5-3, E4-7 |
| Risque | Accès admin par rôle non admin |
| Critères | Politique `EstAdmin`, liste utilisateurs, changement de rôle, désactivation |
| Tests | bUnit — rendu par rôle, 403 si non admin |
| Documentation | Captures d'écran |
| Gate | Gate 3 |

### E5-10 — Expiration/refresh gérés proprement
| Champ | Valeur |
|---|---|
| ID | E5-10 |
| Epic | E5 |
| Prérequis | E5-1, E4-3 |
| Fichiers | `src/MediaLib.Web.Client/Auth/` (gestion expiration), `src/MediaLib.Web/Bff/` (refresh auto) |
| Dépendances | E5-1, E4-3 |
| Risque | Session expirée silencieuse |
| Critères | Refresh contrôlé par BFF, redirection login si expiré, aucun jeton côté navigateur |
| Tests | Test session expirée → redirection |
| Documentation | `02-architecture/05-frontend-blazor.md` |
| Gate | Gate 3 |

---

## PHASE 4 — DURCISSEMENT (Gate 4)

### E6-1 — Serilog + OpenTelemetry + health checks
| Champ | Valeur |
|---|---|
| ID | E6-1 |
| Epic | E6 |
| Prérequis | Phase 3 complète |
| Fichiers | `src/MediaLib.Api/Program.cs` (Serilog, OpenTelemetry, health checks) |
| Dépendances | Phase 3 |
| Risque | Données personnelles dans les logs |
| Critères | Serilog structuré, `TraceId` corrélé, pas de DPI/jetons dans logs, OpenTelemetry (ASP.NET, HttpClient, EF, runtime), `/health/live`, `/health/ready` |
| Tests | Health checks répondent |
| Documentation | `02-architecture/06-observabilite-qualite.md` |
| Gate | Gate 4 |

### E6-2 — Perf EF (projections, index, cache)
| Champ | Valeur |
|---|---|
| ID | E6-2 |
| Epic | E6 |
| Prérequis | Phase 3 complète |
| Fichiers | `src/MediaLib.Infrastructure/` (projections, index) |
| Dépendances | Phase 3 |
| Risque | N+1, requêtes lentes |
| Critères | `AsNoTracking` en lecture, projections `Select`, index appropriés, budget p95 < 150 ms sur `GET /api/livres` |
| Tests | Tests de performance |
| Documentation | Métriques perf |
| Gate | Gate 4 |

### E6-3 — En-têtes sécurité + CSP
| Champ | Valeur |
|---|---|
| ID | E6-3 |
| Epic | E6 |
| Prérequis | Phase 3 complète |
| Fichiers | `src/MediaLib.Api/Program.cs` (headers, CSP) |
| Dépendances | Phase 3 |
| Risque | CSP trop permissive |
| Critères | HSTS, CSP, `X-Content-Type-Options`, `Referrer-Policy`, cookies `HttpOnly`/`Secure`/`SameSite` |
| Tests | Inspection des en-têtes réponses |
| Documentation | `02-architecture/04-securite.md` |
| Gate | Gate 4 |

### E6-4 — E2E Playwright
| Champ | Valeur |
|---|---|
| ID | E6-4 |
| Epic | E6 |
| Prérequis | Phase 3 complète |
| Fichiers | `tests/MediaLib.E2E/` |
| Dépendances | Phase 3 |
| Risque | Parcours non couvert |
| Critères | 1 parcours nominal (visiteur→emprunt→retour), 1 refus (accès interdit), tests axe accessibility |
| Tests | Playwright E2E |
| Documentation | Captures d'écran E2E |
| Gate | Gate 4 |

### E6-5 — Livrables : justification stockage jeton, doc, rétro
| Champ | Valeur |
|---|---|
| ID | E6-5 |
| Epic | E6 |
| Prérequis | E6-1 à E6-4 |
| Fichiers | `08-resultats/justification-stockage-jeton.md`, `08-resultats/retro.md`, `08-resultats/checklist-livrables.md`, `08-resultats/metriques.md`, guides installation/utilisateur/admin/soutenance |
| Dépendances | E6-1 à E6-4 |
| Risque | Documentation incomplète |
| Critères | Checklist livrables 100 % cochée, rétrospective remplie, justification stockage jeton rédigée |
| Tests | Revue documentaire |
| Documentation | Tous les guides |
| Gate | Gate 4 |

---

## BONUS (après Gate 4 uniquement)

| ID | Titre | Dépendance |
|---|---|---|
| B1 | Confirmation e-mail | Gate 4 PASS |
| B2 | OAuth GitHub/Google | Gate 4 PASS |
| B3 | Archivage logique des livres (ADR 0009 B) | Gate 4 PASS + ADR 0009 accepté |
| B4 | Mutation testing du domaine | Gate 4 PASS |

---

## Dépendances transverses

- **DTO figés avant Blazor** : E2-5 doit être terminé avant E5-1.
- **Auth avant Blazor pages protégées** : E4-4 avant E5-2+.
- **SQL Server via Testcontainers** : E1-2+ nécessite Docker.

## Gates et tags

| Gate | Phase | Tag | Condition |
|---|---|---|---|
| Gate 0 | E0 | `phase-0` | E0-1 à E0-4 terminés, verify vert |
| Gate 1 | E1+E2+E3 | `phase-1` | E1-1 à E3-4 terminés, verify vert, OpenAPI snapshot |
| Gate 2 | E4 | `phase-2` | E4-1 à E4-8 terminés, matrice 100 %, tests sécurité |
| Gate 3 | E5 | `phase-3` | E5-1 à E5-10 terminés, E2E nominal |
| Gate 4 | E6 | `phase-4` | E6-1 à E6-5 terminés, checklist 100 % |

---
*Ce plan est mis à jour à chaque story validée dans `08-resultats/progression.md` et `08-resultats/journal.md`.*