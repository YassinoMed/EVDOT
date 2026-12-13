# MediaLib 3.0 — ARCHITECTURE.md

Architecture cible **additive** sur le monolithe modulaire existant (ADR 0001–0015).

## Limites de modules (nouveaux, dans les projets existants)

```
MediaLib.Domain          → entités : Recommendation, RecommendationFeedback,
                           WorkflowDefinition, WorkflowVersion, WorkflowRun, OutboxMessage
                           (invariants + fabriques, zéro dépendance)
MediaLib.Application     → ports : IRecommendationEngine, IWorkflowStore, IWorkflowRunner,
                           IOutboxWriter, IApprovalService ; services de scoring/explaining
                           (purs, testables) ; DTOs via MediaLib.Shared
MediaLib.Infrastructure  → adaptateurs : EF stores, OutboxDispatcher (BackgroundService),
                           similarité sémantique réutilisant IAssistantIndexStore
MediaLib.Api             → endpoints /api/recommandations…, /api/admin/workflows…
                           (policies existantes, deny by default, rate limits)
MediaLib.Web.Client      → sections recommandations + éditeur workflow (primitives G3)
Observability            → Meter "MediaLib.Assistant" + "MediaLib.Recommendations"
                           + "MediaLib.Workflows" (OTel déjà branché sur OTLP)
```

## Règles de dépendance (vérifiées par ArchTests existants)

- Domain : zéro dépendance EF/ASP.NET (test existant).
- Application : pas de providers concrets (interfaces uniquement).
- API : contrats Application uniquement ; aucun `DbContext` dans `Features` (test existant).
- UI : aucun accès direct aux entités ; uniquement `MediaLib.Shared`.
- Jobs (dispatcher) : mêmes policies/policies-nommées que l'API ; pas de contournement d'autorisation.

## Contrats clés

- **Scoring** : `Score = Σ wᵢ × sᵢ` avec `w` configurables (`Recommendations:Weights`),
  scores normalisés [0,1], signaux manquants ignorés (poids redistribués), version de
  stratégie + explication (raison + facteurs) par recommandation.
- **Outbox** : `OutboxMessage(Id, Type, Payload JSON, OccurredOn, ProcessedOn?, Attempts, Status)`
  écrit **dans la transaction métier** ; dispatcher lit/traite (idempotence par
  `(Type, AggregateId)`), retry exponentiel borné, échec final → statut Dead.
- **Workflow** : définition JSON validée (références de nœuds, absence de cycles sur les
  branches interdites, reachabilité) ; exécution = `WorkflowRun` persisté (état par nœud),
  reprise après crash via polling des runs actifs ; actions en liste blanche.

## Compatibilité

- Aucun endpoint existant modifié ; uniquement des ajouts (`/api/recommandations…`,
  `/api/admin/workflows…`).
- Migrations EF **additives** uniquement (pas de `Down()` destructif) ; SQLite via
  initializer additif ; `medialib.db` sauvegardée avant chaque migration de dev
  (`07-dev/backup-sqlite.sh`).
