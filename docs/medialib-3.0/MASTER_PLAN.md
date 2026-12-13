# MediaLib 3.0 — MASTER_PLAN.md

**Statut :** Phase 1 approuvée (2026-12-13) · **Principe :** évolution, jamais remplacement · **Interdits :** commit/push, ops destructives, paiements réels

## Objectifs (du prompt 3.0, mappés sur l'existant)

| Capacité | Base existante | Approche |
|---|---|---|
| Recommandations hybrides | `RecommandationService` (content-based) | Étendre : popularité + collaboratif + sémantique via **vecteurs RAG existants**, explications, feedback |
| Workflows visuels | aucun | Outbox relationnel + moteur versionné + éditeur graphique (primitives G3) |
| Sécurité stricte | ADR 0004/0012/0014, rate limits, audit | Durcissement additif : permissions nommées, ACL RAG, tests d'intrusion ciblés |
| Observabilité | OTel technique présent | Métriques métier + AI/RAG (providers existants), dashboards/alertes documentées |

## Ordre des phases (implémentation)

| # | Phase | Sortie (gate) |
|---|---|---|
| 1 | Architecture & contrats (ce document) | Contrats + registre de tâches approuvés |
| 2 | Observabilité métier + AI/RAG | Métriques OTel émises et testées ; dashboards documentés |
| 3 | Recommandations hybrides | Endpoints + explications + feedback ; évaluation connue (dataset) |
| 4 | Outbox + moteur de workflows | Atomicité outbox, idempotence, tests de course |
| 5 | Éditeur visuel workflows | CRUD/activation/execution dashboard accessibles |
| 6 | Sécurité stricte | Matrices d'autorisation + tests injection/bypass verts |
| 7 | Régression & livraison | Baseline 3.0 vs 2.x : zéro régression, rapport final |

Règle de tranche : chaque phase = inspect → contrats → implémentation additive → tests →
`./07-dev/verify.sh` → diff review → docs → gate AUTO_PASS/NEEDS_REVIEW/BLOCKED/FAILED.
Détail des phases : `PHASES.md` · Architecture : `ARCHITECTURE.md` · Décisions : `DECISIONS.md`
· Suivi & registre de tâches : `PROGRESS.md` · Défauts connus : `KNOWN_ISSUES.md`.
