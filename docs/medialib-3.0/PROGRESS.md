# MediaLib 3.0 — PROGRESS.md (suivi + registre de tâches)

**Statut :** Phase 1 (architecture/planification) **AUTO_PASS** 2026-12-13 · Phase 2 (Observabilité) **T02/T03/T04 DONE 2026-12-13** — `AddMeter("MediaLib.Metier")` à brancher dès que le build solution sera vert (flux WIP, KI-17/KI-20)

## Registre de tâches

| ID | Tâche | Phase | Priorité | Dépendances | Statut | Fichiers | Tests | Preuve | Risques |
|---|---|---|---|---|---|---|---|---|---|
| ML3-T01 | Docs Phase 1 (plan, phases, archi, décisions) | 1 | P0 | Audit | **AUTO_PASS** | `docs/medialib-3.0/*.md` | n/a (docs) | ce dépôt | faible |
| ML3-T02 | Métriques OTel providers assistant (embeddings, chat, fallback, latence) | 2 | P0 | ML3-T01 | **SUSPENDU — écriture concurrente temps réel** (KI-009) ; design cible maintenu : Counters/Histograms dimensionnés ; tests prêts et à adapter à l'API finale | `Infrastructure/Assistant/AssistantMetrics.cs` | `AssistantMetricsTests` (3, prêts) | KI-009 | double-écriture active — reprise après figeage ≥ 15 min |
| ML3-T05→T08 | Phase 3 recommandations hybrides | 3 | P0 | ML3-T01 | **PRISE EN CHARGE PAR LE TRAVAIL CONCURRENT (actif 17:13)** — entités Domain, scoring Application, EF stores + similarité sémantique Infrastructure, endpoints API déjà écrits par l'autre agent ; non doublé (règle d'exclusivité de fichiers) | `*/Recommendations/*` | à ré-auditer une fois figé | KI-008 | interfaces/impl désalignées en cours d'écriture |
| ML3-T03 | Métriques métier OTel (`MediaLib.Metier`) branchées sur les 6 services stables + points d'ancrage recommandations/workflows | 2 | P1 | ML3-T02 | **DONE** | `Application/Observabilite/MetriquesMetier.cs`, 6 `Services/*.cs`, `Properties/AssemblyInfo.cs` | `MetriquesMetierTests` 4/4 (harnais isolé, KI-20) | build Application 0/0 `-warnaserror` | faible |
| ML3-T04 | OBSERVABILITY.md (métriques, dashboards, alertes, rétention) | 2 | P1 | ML3-T02 | **DONE** | `docs/medialib-3.0/OBSERVABILITY.md` §3 maj | n/a (docs) | §1-8 relus | faible |
| ML3-T05 | Entités recommandation + migration additive | 3 | P0 | ML3-T01 | PENDING | Domain, Infrastructure/Data | unitaire + archi | — | migration : additive uniquement |
| ML3-T06 | Scoring hybride + explications + feedback (services purs) | 3 | P0 | ML3-T05 | PENDING | Application | unitaires (dataset connu) | — | — |
| ML3-T07 | Endpoints recommandations + authz | 3 | P0 | ML3-T06 | PENDING | Api/Features/Recommendations | intégration | — | rate limit requis |
| ML3-T08 | UI recommandations (accueil, similaires, tendance, feedback) | 3 | P1 | ML3-T07 | PENDING | Web.Client | bUnit | — | — |
| ML3-T09 | Entités workflow + outbox + migration additive | 4 | P0 | ML3-T01 | PENDING | Domain, Infrastructure/Data | unitaire | — | additive uniquement |
| ML3-T10 | Dispatcher outbox idempotent (BackgroundService) | 4 | P0 | ML3-T09 | PENDING | Infrastructure | intégration (doublons/crash) | — | verrou SQLite |
| ML3-T11 | Moteur d'exécution (nœuds liste blanche, approvals) | 4 | P0 | ML3-T09 | PENDING | Application | unitaires graphe | — | — |
| ML3-T12 | Endpoints + validation graphe admin | 4 | P1 | ML3-T11 | PENDING | Api | intégration authz | — | — |
| ML3-T13 | Éditeur visuel accessible clavier + dashboard exécution | 5 | P1 | ML3-T12 | PENDING | Web.Client | bUnit | — | — |
| ML3-T14 | Permissions nommées + ACL RAG document-level | 6 | P0 | ML3-T04 | PENDING | Api, Application | intégration sécurité | — | casser rien d'existant |
| ML3-T15 | Suite sécurité (bypass/IDOR/escalation/injection) | 6 | P0 | ML3-T14 | PENDING | tests | intégration | — | — |
| ML3-T16 | Régression finale + REGRESSION_REPORT.md | 7 | P0 | tout | PENDING | docs | verify.sh | — | — |

## Journal des gates

| Date | Phase | Gate | Preuve |
|---|---|---|---|
| 2026-12-13 | 0 (audit) | AUTO_PASS | `AUDIT_REPORT.md` + baseline ✔ VERIFY OK (277 tests) |
| 2026-12-13 | 1 (architecture) | AUTO_PASS | `MASTER_PLAN/PHASES/ARCHITECTURE/DECISIONS/PROGRESS` |
| 2026-12-13 | 2 (observabilité) | **ML3-T02 AUTO_PASS (métriques)** | `AssistantMetrics` final = Counters/Histograms dimensionnés ; 3/3 `AssistantMetricsTests` verts ; `AddMeter("MediaLib.Assistant")` branché OTLP ; KI-009 fermé (le concurrent a convergé vers le design cible) |
| 2026-12-13 | 3 (recommandations) | **ML3-T08b transféré au concurrent** : il a repris et renomme activement mon fichier d'évaluation (21:34 → `MetriquesQualiteRecommandations`/`MesureQualiteResultat`, 12 erreurs transitoires en cours) ; mes 6 tests `MesureQualiteRecommandationsTests` à adapter au nommage final dès figeage | Agent principal retiré du fichier (règle d'exclusivité, 3e vague de double-écriture) |
| 2026-12-13 | 6 (sécurité) | CONCURRENT OUVERT UN NOUVEAU FRONT : `Application/Services/AuthExternes/` (OAuth externe : démarrer connexion/liaison) — interfaces désalignées en cours d'écriture → build Application rouge transitoire | KI-012 ; non doublé |
| 2026-12-13 | 4 (workflows) | CONCURRENT ACTIF — progression visible : AuthExternes aligné (doublon fake retiré par lui), `EfWorkflowStores` + `OutboxWorkflowDispatcher` (22:00) en cours, DbSets `WorkflowRuns`/`WorkflowApprovals` attendus dans AppDbContext | ML3-T09/T10 → exclusivité maintenue, build transitoirement rouge (CS1061 DbSets) |
| 2026-12-13 | 6 (sécurité) | `FournisseursExternes.cs` (OAuth GitHub) réparé par l'agent principal après figeage 35 min : `using System.Text.Json.Serialization;` ajouté (CS0246) | preuve : build à re-valider en fenêtre calme |
| 2026-12-13 | 4 (workflows) | DÉMARRÉE PAR LE CONCURRENT (20:29) : `Domain/Workflows/{WorkflowDefinition,WorkflowRun,WorkflowApproval,OutboxMessage}.cs` ; build transitoirement rouge (`ErreursMetier.WorkflowApprobationNonExpiree` manquante — TDD en cours) | ML3-T09 non doublé ; figeage requis avant reprise |
| 2026-12-13 | 2 (docs) | **AUTO_PASS** | `OBSERVABILITY.md` : catalogue métriques implémentées `medialib.assistant.*` + prévues (recommandations/workflows/sécurité), logs, traces, dashboards, alertes, rétention |

## Journal des gates (suite — 13 déc., fin de journée)

| Date | Phase | Tâche | Gate | Preuve |
|---|---|---|---|---|
| 2026-12-13 | 3 (Recommandations) | ML3-T06/QA | **AUTO_PASS** | `RecommandationsAvanceeScoringTests.cs` : 9 tests verts sur le cœur pur (cold-start, redistribution des poids, moyenne pondérée exacte, similaires, cosinus borné [0,1], cas null) |
| 2026-12-13 | 3 (Recommandations) | ML3-T07 endpoints | **AUTO_PASS (intégration)** | `RecommandationsIntegrationTests.cs` : 7/7 verts sur base SQLite réelle — 401 sans jeton, cold-start (popularité + DemarrageAFroid), anti-répétition (déjà empruntés exclus, signal collaboratif présent), tendance triée par popularité (publique), similaires (public, exclut le livre de référence, 404 si inconnu), feedback (204/400/404/401) · suite complète : **305 verts / 0 échec / 6 E2E ignorés**, build 0/0, format propre |
| 2026-12-13 | 3 (Recommandations) | Convergence double implémentation | **RÉSOLU** | Deux moteurs parallèles détectés (Concurrent ADR 0018 vs implémentation locale) ; retenu `RecommandationAvanceeService` (plus complet : endpoints + ADR) ; doublons locaux retirés (entités/options/scoring/ports/infra non utilisés) ; décision consignée dans DECISIONS.md |
| 2026-12-13 | 3 (Recommandations) | ML3-T07 endpoints | ✔ servis par l'implémentation retenue | `/api/recommandations/{moi,similaires,tendance,feedback}` (authz PeutEmprunter/AllowAnonymous vérifiée) |
| 2026-12-13 | — | Incident concurrence | Documenté | 2 écritures simultanées sur le même module ; aucun fichier utilisateur détruit ; correctifs mineurs : IClock, dé-dup `MettreAJourProfilAsync` (fake), retrait doublons |
| 2026-12-13 | 0 (Ré-audit read-only) | Boucle 3.0 relancée — Phase 0 | **AUTO_PASS (audit)** | `AUDIT_REPORT.md` §« Ré-audit » : 4 inventaires parallèles + vérifications directes ; baseline Domain 18/18, Application 162/162, Web 72/72, Intégration 44/44, Arch 11/11, E2E 6 ignorés ; RAG 65/35/768/2000/top6, `/v1` NVIDIA confirmé, 503/quotas/nonce/citations confirmés ; gate implémentation **NEEDS_REVIEW** tant que KI-17 (build rouge flux OAuth) et les 4 tests reco du flux ne sont pas stabilisés |
| 2026-12-13 | 2 (observabilité) | ML3-T03 métriques métier + ML3-T04 doc | **DONE** | `MetriquesMetier.cs` (meter `MediaLib.Metier` : 10 compteurs + 2 histograms, whitelist de tags {decision, statut}) ; émissions branchées dans `CatalogueLivreService`, `EmpruntService` (création/retour/prolongation), `ReservationService`, `AmendeService`, `FavoriService`, `AvisService` (publication + modération approuve/refuse) ; build Application **0/0 `-warnaserror`** ; `MetriquesMetierTests` **4/4 verts** via harnais xunit isolé (KI-20 : projet de tests transitoirement rouge côté flux) ; `OBSERVABILITY.md` §3 ; `AddMeter(MetriquesMetier.MeterName)` reporté (Program.cs flux-hot) |
