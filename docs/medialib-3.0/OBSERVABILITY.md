# MediaLib 3.0 — OBSERVABILITY.md (2026-12-13)

## 1. Pipeline actuel (implémenté)

- **OpenTelemetry** déjà branché dans `src/MediaLib.Api/Program.cs` : traces (ASP.NET Core,
  HttpClient), metrics (ASP.NET Core, HttpClient, runtime) et exporteur **OTLP** conditionnel
  (`Observabilite:Otlp:Endpoint`).
- **Nouveau (ML3-T02)** : source de métriques `MediaLib.Assistant` ajoutée au pipeline via
  `AddMeter(...)` — collectée par n'importe quel backend OTLP (Prometheus, Grafana, Jaeger).

## 2. Catalogue des métriques AI/RAG (`MediaLib.Assistant`, implémentées et testées)

| Instrument | Nom | Type | Dimensions | Émetteur | Usage |
|---|---|---|---|---|---|
| Counter | `medialib.assistant.embeddings` | long cumulatif | `usage` ∈ {document, requete} | `GeminiEmbeddingProvider` (par lot) | volume d'indexation/recherche |
| Histogram | `medialib.assistant.embedding.duration` | secondes | `usage` | idem | latence embedding (SLO base : p95 < 2 s) |
| Counter | `medialib.assistant.generations` | long cumulatif | `fournisseur` ∈ {gemini, nvidia} | `GeminiChatProvider` / `NvidiaChatProvider` | volume par fournisseur |
| Histogram | `medialib.assistant.generation.duration` | secondes | `fournisseur` | idem | latence génération (SLO base : p95 < 10 s) |
| Counter | `medialib.assistant.fallback` | long cumulatif | `primaire` = gemini | `AssistantProviderRouter` | **taux de fallback** = fallback / (fallback + generations[gemini]) |

Garanties : dimensions **non sensibles** (jamais de prompt, jamais d'identifiant
utilisateur) ; `AssistantMetricsTests` (3) verrouillent noms, tags et valeurs.
Indicateurs dérivés : **disponibilité fournisseur** (générations par fournisseur vs
échecs — exceptions loguées), **quotas** : les compteurs utilisateur restent en DB
(`AssistantMessages`) et alimentent l'endpoint admin `/api/admin/assistant/statistiques`.

## 3. Métriques métier (`MediaLib.Metier`, implémentées et testées — ML3-T03)

Source : `src/MediaLib.Application/Observabilite/MetriquesMetier.cs` (couche Application,
aucune dépendance Infrastructure). Export OTLP : `AddMeter(MetriquesMetier.MeterName)`
dans `Program.cs` — **reporté** tant que le build solution est rouge côté flux WIP (KI-20).

| Instrument | Nom | Type | Dimensions | Émetteur (point de succès) |
|---|---|---|---|---|
| Counter | `medialib.metier.livres.crees` | long | — | `CatalogueLivreService.CreerAsync` |
| Counter | `medialib.metier.emprunts.crees` | long | — | `EmpruntService` (création) |
| Counter | `medialib.metier.emprunts.retours` | long | — | `EmpruntService` (retour, après commit) |
| Counter | `medialib.metier.emprunts.prolongations` | long | — | `EmpruntService` (prolongation) |
| Counter | `medialib.metier.reservations.creees` | long | — | `ReservationService` (création) |
| Counter | `medialib.metier.reservations.annulees` | long | — | `ReservationService` (annulation) |
| Counter | `medialib.metier.amendes.payees` | long | — | `AmendeService` (paiement) |
| Counter | `medialib.metier.amendes.annulees` | long | — | `AmendeService` (annulation staff) |
| Counter | `medialib.metier.favoris.ajoutes` | long | — | `FavoriService.AjouterAsync` |
| Counter | `medialib.metier.avis.publies` | long | — | `AvisService` (publication) |
| Counter | `medialib.metier.avis.moderes` | long | `decision` ∈ {approuve, refuse} | `AvisService` (modération) |
| Counter | `medialib.metier.recommandations.generees` | long | — | **ancrage phase 3** |
| Histogram | `medialib.metier.recommandation.generation.duration` | secondes | — | **ancrage phase 3** |
| Counter | `medialib.metier.workflows.executions` | long | `statut` ∈ {succes, echec, annule} | **ancrage phase 4** |
| Histogram | `medialib.metier.workflow.execution.duration` | secondes | — | **ancrage phase 4** |

Garanties : **whitelist de tags** = {`decision`, `statut`} uniquement — jamais
d'identifiant utilisateur, de contenu ou de PII (ML3-004) ; `MetriquesMetierTests` (4)
verrouillent les noms d'instruments, l'incrément des compteurs et la décision bornée.

### 3bis. Métriques prévues aux phases suivantes

| Phase | Instrument | Dimensions |
|---|---|---|
| 4 (workflows) | `medialib.metier.outbox.pending` (jauge) | — |
| 6 (sécurité) | `medialib.security.events` {type, resultat} | types d'événements (jamais d'acteurs) |

Instrumentation : même pattern (`Meter` dédié par module + helpers `Enregistrer*` +
tests), ajouté aux `AddMeter(...)` du pipeline.

## 4. Logs

- Structurés JSON console (UTC, scopes) — existant (`Program.cs`).
- Corrélation : `traceId` déjà présent dans tous les ProblemDetails et l'audit.
- **Règles** (rappel) : jamais de jetons/mots de passe/clés ; les prompts ne sont jamais
  journalisés (seuls fournisseur/modèle/jetons/latence sont persistés côté assistant).

## 5. Traces (chemin cible)

HTTP → Minimal API → `AssistantService` → (embedding → index store → scoring) →
fournisseur (span HttpClient existant) → DB → réponse. Les spans HttpClient vers
Gemini/NVIDIA sont déjà capturés par `AddHttpClientInstrumentation()`.

## 6. Dashboards (à créer côté backend OTLP)

| Dashboard | Panels (à partir des métriques ci-dessus) |
|---|---|
| Application Health | health checks, taux d'erreur ASP.NET, latence p95 |
| AI/RAG | générations par fournisseur, latence p95 génération/embedding, **taux de fallback**, quota consommé (endpoint admin) |
| Métier | `medialib.metier.*` : livres créés, emprunts (créés/retournés/prolongés), réservations, amendes, avis (publiés/modérés), favoris |
| Recommandations / Workflows | `medialib.metier.recommandations.*` / `medialib.metier.workflows.*` (phases 3-4) |
| Sécurité | volumes d'audit par action (`JournalAudit`), 4xx sur `/api/auth/*` |

## 7. Alertes proposées (seuils initiaux, ajustables)

| Alerte | Condition | Sévérité |
|---|---|---|
| Fournisseurs AI indisponibles | `assistant-indisponible` 503 > 5 en 10 min | Critical |
| Fallback excessif | fallback > 50 % des générations sur 15 min | Warning |
| Latence génération | p95 > 15 s sur 10 min | Warning |
| Erreurs 5xx API | > 1 % sur 10 min | Critical |
| Backlog (Phase 4) | outbox non traités > 500 ou âge > 15 min | Warning |
| Échec workflows | `medialib.metier.workflows.executions[statut=echec]` > 5 en 10 min | Warning |

## 8. Confidentialité & rétention

- Télémétrie : aucune PII, aucun contenu de conversation (garanti par design des
  dimensions + tests).
- Rétention recommandée côté backend OTLP : 30 jours metrics, 14 jours traces
  (politique à valider par le data owner — D-013 enterprise toujours ouvert).
- Accès aux dashboards : réservé aux administrateurs.
