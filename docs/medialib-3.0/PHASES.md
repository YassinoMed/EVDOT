# MediaLib 3.0 — PHASES.md (critères d'acceptation par phase)

## Phase 2 — Observabilité métier + AI/RAG (tranche ①, EN COURS)
- [ ] `Meter` "MediaLib.Assistant" : compteurs embeddings/générations par fournisseur, latence (histogramme), taux de fallback, citation de couverture — émis par `GeminiEmbeddingProvider`, `GeminiChatProvider`, `NvidiaChatProvider`, `AssistantProviderRouter`.
- [ ] Métriques métier : recommandations générées, workflows exécutés (extensible aux phases suivantes).
- [ ] Aucune donnée personnelle ni prompt dans les dimensions de métriques (redaction stricte).
- [ ] Tests : assertions sur la publication des métriques via `MetricCollector` (bUnit-free, unitaire).
- [ ] `OBSERVABILITY.md` : liste des métriques + dashboards/alertes proposés.

## Phase 3 — Recommandations hybrides
- [ ] Score = Σ poids × score normalisé (contenu/popularité/collaboratif/sémantique), poids configurables, version de stratégie journalisée.
- [ ] Cold-start (populaires + intérêts explicites) ; exclus livres indisponibles/déjà empruntés ; déduplication.
- [ ] Endpoints : `GET /api/recommandations`, `GET /api/livres/{id}/similaires`, `GET /api/recommandations/tendance`, `POST /api/recommandations/{id}/feedback` (authentifiés, owner-only).
- [ ] Explications : raison textuelle + facteurs par livre recommandé.
- [ ] Évaluation : dataset connu (Precision@K, NDCG@K, coverage) — exécuté en test ; **aucune revendication de qualité sans mesure**.
- [ ] UI : sections Accueil (personnalisées/similaires/tendance) + feedback ; accessibilité G3.

## Phase 4 — Outbox + moteur de workflows
- [ ] Table outbox (ajout additif) commitée **dans la même transaction** que l'événement métier ; dispatcher `BackgroundService` idempotent (clé de dédup), retries/backoff, DLQ logique.
- [ ] Définitions versionnées (id, version, statut, trigger, nœuds, arêtes, permissions) ; validation du graphe avant activation (références, cycles interdits, nœuds inatteignables).
- [ ] Nœuds : trigger/condition/branch/action/delay/notification/approval/end ; **aucun code arbitraire** (actions en liste blanche).
- [ ] Approbation humaine obligatoire pour actions sensibles ; historique d'exécution.
- [ ] Tests : atomicité outbox, doublons, désordre, crash/reprise, versions, exécution non autorisée.

## Phase 5 — Éditeur visuel
- [ ] Éditeur graphe accessible au clavier (nœuds/edges), validation en direct, simulation, historique de versions, dashboard d'exécution ; réutilise tokens G3 ; Admin only.

## Phase 6 — Sécurité stricte
- [ ] Permissions nommées (D-010) mappées sur les rôles ; deny by default partout (API + jobs).
- [ ] RAG : ACL document-level avant retrieval, tests d'injection étendus (contexte hostile).
- [ ] Tests sécurité : bypass auth/authz, IDOR, escalation, rate-limit, fuite de secrets — tous verts.

## Phase 7 — Régression & livraison
- [ ] Re-run baseline 2.x (277 tests) : zéro régression ; rapport final `REGRESSION_REPORT.md` ; statut final ∈ {READY_FOR_REVIEW, READY_FOR_STAGING, BLOCKED, FAILED}.
