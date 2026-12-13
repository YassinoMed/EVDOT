# AUDIT_REPORT — MediaLib 3.0 · Phase 0 (lecture seule)

**Date :** 2026-12-13 · **Mode :** AUDIT uniquement — aucun code, schéma, configuration ou dépendance modifié par ce programme.
**Preuves antérieures réutilisées** : `docs/enterprise/01-audit/*` (audit Enterprise du 12 déc.), `03-decisions/0001–0017`, journal `08-resultats/journal.md`. Toute donnée critique a été **revérifiée aujourd'hui**.

---

## 1. Résumé exécutif

MediaLib est déjà une plateforme **fonctionnelle et testée** (médiathèque + assistant RAG hybride Gemini/NVIDIA) : build strict 0/0, **267 tests verts / 0 échec / 6 ignorés** (E2E conditionnés), format propre. L'assistant RAG vérifié au code répond à toutes les exigences listées dans le prompt (65/35, 2 000 fragments, top 6, 768 dimensions, repli fournisseur, 503, quotas, anti-injection, citations). Le suspect historique « `/v1` manquant côté NVIDIA » est **infirmé** : le code protège explicitement le piège du slash final et l'URL effective est correcte.

Les quatre chantiers MediaLib 3.0 (recommandations hybrides, automatisation visuelle, sécurité stricte, observabilité) partent donc d'une base saine : chacun est un **ajout** dans le monolithe modulaire existant, pas une refonte. Risque n°1 : le travail **parallèle actif** dans le dépôt (115 entrées git modifiées/non suivies, ADR 0013–0017 publiés pendant la nuit) — tout correctif doit éviter les fichiers chauds et revérifier l'état avant édition.

## 2. Inventaire d'architecture (revérifié)

- **SDK** .NET 10.0.404 (`global.json`), `net10.0` partout, build `-warnaserror`.
- **Projets** : Domain / Shared / Application / Infrastructure / Api / Web / Web.Client + 6 projets de tests + ArchTests (NetArchTest, 11 règles vertes).
- **Dépendances vérifiées par tests** : Domain ⊄ EF/AspNetCore · Application ⊄ EF · Shared pur · Web & Client jamais vers Api/Infrastructure/Domain · Features API jamais vers DbContext.
- **Hébergement frontend** : Blazor Web App **Auto** (serveur interactif + WASM), BFF cookie `__Host-` HttpOnly/Secure/Strict + anti-CSRF + proxy injectant le Bearer côté serveur.
- **Bases** : SQLite (dev, `EnsureCreated` + FTS5) / SQL Server (prod-like, migrations EF).
- **Observabilité présente** : OpenTelemetry (traces/métriques, export OTLP conditionnel), Serilog package référencé (non utilisé — voir dette), logs JSON console, audit-middleware sur mutations.
- **Projets de démarrage** : `MediaLib.Api` (http://localhost:5080) et `MediaLib.Web` (https://localhost:5082). `dotnet run` **à la racine échoue** (« Il n'existe aucun projet à exécuter ») — c'est attendu : la racine ne contient que `MediaLib.slnx`. Les `launchSettings.json` (Web 5082, Api 5080) existent désormais et standardisent les ports.

## 3. Inventaire fonctionnel (statuts)

| Fonction | Statut | Preuve (classes / endpoints / tests) |
|---|---|---|
| Catalogue (livres, auteurs, catégories) | **COMPLETE** | `CatalogueLivreService`, CRUD `/api/livres\|auteurs\|categories`, ArchTests + CRUD tests |
| Recherche plein-texte | **COMPLETE** | FTS5 paramétré, filtres, tri en liste blanche, pagination serveur |
| ISBN | **COMPLETE** | VO `Isbn` (10/13 + clé), unicité `UX_Livres_Isbn` |
| Couvertures | **COMPLETE** | upload 2 Mo + magic bytes, nommage serveur |
| Import/export CSV, rapports PDF | **COMPLETE** | `CsvImportExportService`, `PdfRapportService` |
| Circulation (emprunts/retours/prolongations) | **COMPLETE** | R1–R8 testés, tx sérialisable + réessai, 409 contrôlé |
| Réservations FIFO | **COMPLETE** | file par Id, retrait 3 j, honorée/expirée ; **bug de rang doublé corrigé (13 déc.)** |
| Exemplaires / inventaire | **PARTIAL** | états, code-barres, emplacements ; sessions d'inventaire formalisées absentes |
| Amendes | **COMPLETE** | 50 c/j plafond 1 500 c, payer/annuler tracés |
| Favoris / Avis modérés / Notifications | **COMPLETE** | unicité, modération, cloche non lues |
| Identité & accès | **COMPLETE** | JWT 15 min + rotation avec détection de réutilisation (famille révoquée), HIBP, TOTP 2FA, verrouillage 5/15 min, 3 rôles + 3 politiques, BFF cookie |
| Administration | **COMPLETE** | utilisateurs/rôles, activation, sauvegardes, journal d'audit |
| Assistant IA / RAG | **COMPLETE** (cœur) — évals & Copilot admin **PARTIAL** | voir §6 |
| Sessions d'inventaire, automatisation, paiements réels, bibliothèque numérique, analytique avancée, RFID, kiosque | **MISSING** | feuille de route Enterprise ; **hors périmètre immédiat MediaLib 3.0** (4 chantiers ciblés) |
| Recommandations personnalisées | **PARTIAL** | `RecommandationService` à base de règles (historique) ; pas de scoring hybride multi-signaux |

## 4. Inventaire technologique (revérifié)

.NET 10.0.404 · EF Core 10.0.16 (Sqlite/SqlServer/Design) · Identity EF 10.0.16 · JwtBearer 10.0.16 · Components.WebAssembly(.Server)/Authorization 10.0.16 · HybridCache & Http.Resilience 10.11.1 · OTel 1.21.0 · Testcontainers.MsSql 4.17.0 · Respawn · bUnit 2.15.2 · Playwright 1.65.1 · xunit 2.9.3 · **0 package vulnérable** (scan du 13 déc., packages passés 10.0.15→10.0.16, ADR 0015). Frontend : CSS custom properties (thèmes clair/sombre), GSAP/Lenis vendored (ADR 0013), aucun CDN.

## 5. Base de données (revérifié, sans exécuter de migration)

- 1 migration initiale + `AddAssistantRag` (additive : 6 tables, `Down()` ne supprime que ces 6).
- Contraintes vivantes : `CK_Livres_Stock`, unicités (ISBN, code-barres, e-mail, favori, avis, hash de token), `RowVersion` (SQL Server seulement).
- Concurrency : emprunt en tx **sérialisable** + 1 réessai ; violations d'unicité traduites en **409** (correctif du 13 déc., testé) — plus jamais 500.
- Risques connus (résiduels) : `NombreDisponibles` = compteur agrégé (l'autorité réelle devrait dériver des états d'exemplaire + réservations — R-10 du registre de risques) ; SQLite sans `RowVersion` (tx sérialisable + contraintes compensent ; testé).

## 6. Audit RAG (exigences du prompt vs code, aujourd'hui)

| Exigence | Code | Verdict |
|---|---|---|
| Entités catalogue indexées | `AssistantIndexer` : sources `livre`/`auteur`/`categorie` | ✅ |
| `text-embedding-004` + 768 dims | `AssistantOptions.GeminiModeleEmbedding`, `DimensionsEmbedding=768` | ✅ |
| Similarité cosinus en mémoire, ≤ 2 000 fragments | `MaxChunksEnMemoire=2000`, cosinus dans `AssistantRetriever` | ✅ |
| Hybride 65 % vecteur + 35 % lexical, top 6 | `0.65*Cosinus + 0.35*lexical` (ligne 50), `MaxContextChunks=6`, `.Take(limite)` | ✅ |
| Contexte personnel dynamique, isolation | `AssistantContextBuilder` à la volée [P1], 404 pour autrui, tests d'isolation | ✅ |
| Repli fournisseur + 503 | `AssistantProviderRouter` (clés DI), 503 `assistant-indisponible` testé | ✅ |
| Quotas / anti-injection / citations / ProblemDetails | 100/24 h (429), nonce par requête, `[S#][P#][A#]` validées, RFC 9457 | ✅ |
| **Endpoint NVIDIA avec `/v1`** | `NvidiaBaseUrl=https://integrate.api.nvidia.com/v1` + `TrimEnd('/')+"/"` **et** chemin relatif `chat/completions` → URL effective correcte ; commentaire explicite du piège dans `InfrastructureServiceCollectionExtensions.cs:117-121` | ✅ **défaut absent** |
| Modèle | config actuelle : chat `nvidia/nemotron-3.5-lightning-30b-a3b`, embedding `nvidia/nemotron-3.5-embed-8b` (+ `NvidiaEmbeddingProvider` de secours, ADR 0017) | ⚠️ le prompt cite `nvidia/nemotron-3.5-bolt-e4b` : **nom configurable**, pas un défaut ; trancher en Phase 1 |
| Nuances vécues | `chat_template_kwargs.enable_thinking=false` + repli `reasoning_content` (modèles de raisonnement NIM) | ✅ robuste |
| Clés API | absentes (`""`) → 503 attendu en live ; live-test antérieur sur base de dev réelle documenté (journal) | ⚠️ à rejouer avec clés |

**Lacunes RAG pour 3.0** : pas de reranker dédié, pas de harnais d'évaluation (pertinence/hallucination), pas de comptage de coût €, copilot bibliothécaire limité aux agrégats.

## 7. Sécurité (revérifié)

Rotation + détection de réutilisation des refresh tokens (hashés, famille révoquée) ; verrouillage 5/15 min ; HIBP ; TOTP ; rate limiting auth 10/min/IP + assistant 20/min + admin 5/min ; en-têtes sécurité ; ProblemDetails partout ; FTS paramétré ; upload vérifié par magic bytes ; secrets hors dépôt ; audit sans corps ni secrets. **Défaillances corrigées récemment** : doublon de favori sous concurrence (500→409), rang FIFO dupliqué. **Axes Phase 4** : rate limiting généralisé, email verification/reset, CSP côté Web host (actuellement `frame-ancestors 'self'` seulement), revocation de session par appareil, WebAuthn (absent), rotation de clés (absente).

## 8. Performance

Mesures Phase 0 : suite complète ~50 s (dont intégration 13 s). Points chauds identifiés par lecture : `ListerAsync` (emprunts) charge **tous** les livres/auteurs pour mapper (N+1 potentiel sur utilisateurs), recherches `ListeAsync` full-table, cosinus O(N·768) sur ≤ 2 000 fragments (acceptable), absence de cache sur catalogue public (HybridCache référencé mais inutilisé). Tests de charge : **absents** (à créer en Phase 7 contre environnement approuvé).

## 9. Tests baseline (exécutés aujourd'hui)

`dotnet build -warnaserror` → **0/0** · `dotnet test` → **Domain 18, Application 149, Web.Tests 65, Integration 24, Arch 11 = 267 verts, 0 échec, E2E 6 ignorés (gated `E2E_BASE_URL`, dont un nouveau test d'erreurs console WASM)** · `dotnet format --verify-no-changes` → propre. **Échecs préexistants** : aucun (les 4 avis NuGet de la veille sont soldés par ADR 0015).

## 10. Risques

1. **Travail parallèle actif** : 115 entrées git modifiées/non suivies ; ADR 0013–0017 en quelques heures ; risque de collision et de churn d'empreintes WASM (serveurs à redémarrer après build — documenté). → Règle : revérifier `git diff` du fichier avant édition ; un propriétaire d'intégration.
2. Compteur de disponibilité ≠ état réel des exemplaires (R-10).
3. E2E ignorés sans serveur (6) — mais un test console-errors WASM existe ; prévoir un job CI qui démarre l'app.
4. Pas de `dotnet watch` : redémarrage manuel après chaque build (procédure documentée + launchSettings ajoutés).

## 11. Dette technique

Serilog et YARP référencés non utilisés (à retirer avec ADR ou utiliser) · HybridCache référencé inutilisé · `Livre.RowVersion` ignoré sous SQLite · pas d'e-mail de confirmation/reset · migrations Release/Debug coexistantes dans `obj` (procédure de rebuild propre documentée).

## 12. Améliorations proposées (séquence recommandée)

**Phase 1** : contrats des 4 modules (Recommandations, Workflows, Security, Observability) + registre de tâches.
**Phase 2** : moteur de recommandation hybride (content + collaborative + popularité + sémantique réutilisant les vecteurs existants, scoring normalisé configurable, explications, feedback) — l'infrastructure embeddings existe déjà : **réutiliser `AssistantIndexChunk.Vecteur`**, ne pas re-générer.
**Phase 3** : moteur de workflows versionnés + outbox + éditeur visuel (réutiliser Blazor existant).
**Phase 4** : durcissement (rate limiting global, CSP Web, sessions, tests d'autorisation systématiques).
**Phase 5** : observabilité OTel complète (technique + métiers + RAG : latences embedding/retrieval, repli fournisseur, couverture citations) — l'ossature OTel existe.
**Phase 6-9** : intégration UI, régression complète, validation par preuves, livraison `READY_FOR_REVIEW`.

## 13. Fichiers/composants intangibles (sauf ADR + revue)

`MediaLib.Web.Client` (contrat Shared uniquement) · `AppDbContext` migrations existantes (additives uniquement) · comportement auth (JWT/BFF/rotation) · endpoints publics existants · les 267 tests (aucun affaiblissement) · `AssistantRetriever`/`AssistantContextBuilder`/`AssistantProviderRouter` (RAG existant — extension, pas remplacement) · fichiers chauds du processus parallèle (`MainLayout.razor`, `Pagination.razor`, `ErreursMetier.cs`, `AppDbContext.cs`, `BffProxy.cs`, ADR 0013–0017…).

## 14. Décision de sortie de Phase 0

**EXIT GATE : PASSED.** Aucun inconnu critique bloquant : baseline verte, RAG conforme, endpoint NVIDIA validé, risques identifiés et traçés. L'architecture Phase 1 est proposée dans `ARCHITECTURE.md` (à faire valider avant tout code 3.0).

---

# RÉ-AUDIT PHASE 0 — 2026-12-13 (boucle 3.0 relancée, read-only)

Aucune modification de code applicatif pendant cet audit. 4 inventaires parallèles (techno, fonctionnel, RAG, sécurité/observabilité) + vérifications directes. L'état du dépôt a évolué depuis l'audit initial : le flux concurrent a commité `83b7005` (fix `/profil`) et travaille sur les logins externes (OAuth).

## A. État du dépôt (protégé)

- Branche `main`, **devant `origin/main` de 1 commit** (`83b7005`), ~125 fichiers modifiés/non suivis (flux Assistant/Recommandations/Workflows non commités + travail local) — **préservés tels quels**.
- `dotnet run` à la racine échoue (aucun projet à la racine) : démarrages réels = `src/MediaLib.Api` (http://localhost:5080) et `src/MediaLib.Web` (https://localhost:5091) via `launch-frontend.sh`.

## B. Baseline build & tests (2026-12-13, binaires du dernier build vert)

| Contrôle | Résultat |
|---|---|
| `dotnet build MediaLib.slnx -warnaserror` | 🔴 **12 erreurs** — toutes flux concurrent WIP : membres logins externes (`AjouterLoginAsync`, `TrouverParLoginAsync`, `RetirerLoginAsync`, `LoginsAsync`, `AUnMotDePasseAsync`, `CreerSansMotDePasseAsync`) ajoutés à `IUtilisateurRepository` sans implémentation dans `EfUtilisateurRepository` ni `FakeUtilisateurRepository`. **Échec pré-existant du flux, pas de l'audit** — à résoudre par le flux propriétaire avant toute implémentation. |
| Domain.Tests | ✅ 18/18 |
| Application.Tests | ✅ 162/162 (--no-build) |
| Web.Tests (bUnit) | ✅ 72/72 (incl. 2 NavMenu/sidebar) |
| Api.IntegrationTests | ✅ 44/44 (incl. 2 cache catalogue ADR 0019) |
| ArchTests | ✅ 11/11 |
| E2E Playwright | ⏭ 6 ignorés (gated `E2E_BASE_URL`) ; test auto-scroll assistant ✅ vérifié en isolation avec env |
| `dotnet format --verify-no-changes` | ✅ propre |
| `dotnet list package --vulnerable --include-transitive` | ✅ aucun package vulnérable |
| Health checks (serveurs live) | ✅ `/health/live` 200, `/health/ready` 200 |
| Sonde navigateur `/profil` | ✅ corrigé : cause = binaire Web périmé (pré-`83b7005`, appel `/bff/user` → 404) ; rebuild Web 0/0 + restart → page « Mes informations », formulaire pré-rempli, 0 erreur console, sous-pages OK |

## C. Inventaire technologique (vérifié)

- .NET 10, SDK **10.0.404** (`global.json`), `TreatWarningsAsErrors` + analyzers `latest-recommended`, CPM (EF Core 10.0.16, JwtBearer/Identity 10.0.16, HybridCache + Http.Resilience 10.11.1, Serilog 10.0.0, OTel 1.21.0, Scalar 3.2.0, tests xunit 2.9.3/bUnit 2.15.2/Playwright 1.65.1/NetArchTest 1.3.2/Shouldly 4.3.0).
- 13 projets `.slnx` net10.0. Blazor **Web App Auto** (Server + WASM), BFF cookie `__Host-medialib-session` hand-rolled + proxy `/api/{**path}` ; **YARP épinglé mais inutilisé** (dette S-10).
- EF Core double provider : SQLite dev (`EnsureCreated` + FTS5, ADR 0011) / SQL Server prod (`MigrateAsync`), 2 migrations, `AppDbContext : IdentityDbContext<AppUser>`.
- Aucun `BackgroundService` (pas d'outbox opérationnel — WorkflowRunner = skeleton sans consommateur, KI-011).
- CI `.github/workflows/ci.yml` : restore/build strict/format/tests/vuln-gate.

## D. Inventaire fonctionnel (85 routes API + 28 pages Blazor)

Tout le périmètre énoncé est **COMPLETE** et testé : catalogue (CRUD, FTS5, cache ADR 0019), auteurs, catégories, emprunts (R1–R3, R7, R8, prolongation, tx sérialisables, 409 concurrence), réservations FIFO, amendes (0,50 €/j, plafond 15 €), favoris, avis+modération, notifications, exemplaires/inventaire, auth (inscription/connexion/refresh rotatif/déconnexion/moi), compte (profil, 2FA TOTP, HIBP, changement MDP), admin utilisateurs, journal d'audit, statistiques, rapports PDF, import/export CSV, couvertures (magic bytes 2 Mo), sauvegardes, assistant RAG + admin assistant (stats/signalements/reindex), recommandations v1.
**PARTIAL/IN-PROGRESS** : recommandations hybrides ADR 0018 (flux concurrent actif, 4 tests rouges, feedback non persisté en v1) ; **MISSING** : workflows (Domain/Application skeleton seulement : pas de persistance, endpoints, DI, tests), OAuth externe (ports stubs `IEtatOauthStore`/`IFournisseursExternes` sans implémentation).

## E. Audit RAG — verdicts (vérifiés en code)

| Affirmation | Verdict | Preuve |
|---|---|---|
| 65 % vectoriel / 35 % lexical | ✅ | `AssistantRetriever.cs:50` |
| 768 dimensions | ✅ config (non forcé à l'exécution — simple check d'égalité de longueur) | `AssistantOptions.cs:30` |
| Max 2 000 chunks en mémoire | ✅ | `AssistantOptions.cs:36` → `AssistantService.cs:87` |
| Top 6 | ✅ | `AssistantOptions.cs:33` `MaxContextChunks = 6` |
| Cosinus en mémoire | ✅ | `AssistantRetriever.cs:71-97` |
| Gemini `text-embedding-004` | ✅ | `AssistantOptions.cs:16` |
| NVIDIA conserve `/v1` (le « /v1 manquant » est infirmé) | ✅ | `TrimEnd('/') + "/"` (`InfrastructureServiceCollectionExtensions.cs:127`) → `https://integrate.api.nvidia.com/v1/chat/completions` (`NvidiaChatProvider.cs:43`) |
| Modèle `nemotron-3.5-bolt-e4b` | ⚠️ **n'existe pas dans le dépôt** : config = `nvidia/nemotron-3.5-lightning-30b-a3b` (`appsettings.json:23`), défaut code = `meta/llama-3.3-70b-instruct` (KI-003) | — |
| Fallback Gemini→NVIDIA + 503 | ✅ | `AssistantProviderRouter`/`AssistantEmbeddingRouter` → `AssistantUnavailableException` → 503 (`GlobalExceptionHandler.cs:30-36`) |
| Quotas | ✅ rate limit `assistant` 20/min + quota 100 msg/24 h → 429 ; 50 conversations → 409 | `Program.cs:121-130`, `AssistantService.cs:52-77` |
| Anti-injection nonce | ✅ délimiteurs `…_<nonce>` 12 car., neutralisation sortie | `AssistantPrompts.cs:45-62,109-113` |
| Citations `[S#][P#][A#][D#]` + live-BD | ✅ | `AssistantPrompts.cs:14`, `AssistantContextBuilder.cs:118-145` |
| Contexte perso dynamique non indexé ; catalogue public seul indexé | ✅ | `AssistantContextBuilder.cs:41-91`, `AssistantIndexer.cs:12-14` |
| Rebuild index atomique (STAB-003) + réutilisation SHA-256 | ✅ | `EfAssistantIndexStore.RemplacerAsync` (tx), tests `EfAssistantIndexStoreStabilityTests` |
| Vecteur stocké | ⚠️ `nvarchar(max)` JSON, pas une colonne vectorielle typée | migration `20261212210459_AddAssistantRag.cs:47` |
| ACL documentaire avant retrieval | ⚠️ aucune — safe car index 100 % public ; ACL au niveau conversation (`AppartientA` → 404) | `AssistantService.cs:64,205,251,287` |
| Streaming | ❌ volontairement absent (ADR 0014 « pas de streaming en v1 ») | — |
| Métriques `MediaLib.Assistant` (sans PII/prompts) | ✅ | `AssistantMetrics.cs`, `AddMeter` `Program.cs:161` |

## F. Sécurité & observabilité — verdicts

CONFIRMÉ : JWT HS256 15 min (algo épinglé, clé ≥ 256 bits), refresh rotatif haché + révocation de famille, BFF `__Host-` + anti-CSRF, TOTP 2FA, HIBP, lockout 5/15, deny-by-default, policies 3 rôles, IDOR serveur (404), 22 pages `[Authorize]`, en-têtes API complets + HSTS, ProblemDetails sans fuite, validation DTO, upload magic-bytes, 0 secret en dur (user-secrets), journal d'audit (mutations, sans corps), Serilog+OTel+health côté API, HybridCache ADR 0019.
GAPS tracés (S-01…S-10 dans `SECURITY.md`) : rate limiting généralisé + `Retry-After` 429 + `ForwardedHeaders`, CSP Web report-only (S-02), matrice de tests IDOR systématique (S-03), rétention/tamper-evidence audit (S-08), ACL documentaire RAG (S-09, cf. E), pas de cap de taille sur l'import CSV, Serilog/PII-redaction uniquement côté API, YARP/HealthChecks.EFCore inutilisés (S-10), aucun job background/outbox opérationnel.
⚠️ **Action sécurité requise hors dépôt** : les deux clés NVIDIA `nvapi-…` collées en clair dans le chat doivent être **révoquées/rotatées** sur le portail NVIDIA.

## G. Sortie de Phase 0 (ré-audit)

**Audit : AUTO_PASS** (inventaires complets, baseline tests verte sur binaires du dernier build vert, RAG conforme, risques tracés).
**Gate d'implémentation : NEEDS_REVIEW** — deux bloqueurs externes à l'audit : (1) build strict rouge (WIP flux OAuth sur `IUtilisateurRepository`), (2) 4 tests recommandations rouges (flux ADR 0018). Aucun code 3.0 nouveau ne doit être écrit tant que le flux concurrent n'a pas stabilisé `main` ; les fichiers chauds du flux restent leur propriété (pas d'édition concurrente).
