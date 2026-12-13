# MediaLib 3.0 — DECISIONS.md (registre des décisions 3.0)

| ID | Décision | Justification | Statut |
|---|---|---|---|
| ML3-001 | Observabilité **avant** recommandations/workflows | Fondation commune ; mesurer les providers existants sans modifier leur logique | Accepté |
| ML3-002 | Réutiliser les vecteurs RAG (768-d, `AssistantIndexStore`) pour la similarité sémantique | Pas de re-embedding ni de seconde base vectorielle ; cohérence 65/35 déjà validée | Accepté |
| ML3-003 | Outbox **relationnel**, pas de broker | Pas de dépendance opérationnelle tant que le besoin n'est pas démontré (aligné D-009 enterprise) | Accepté |
| ML3-004 | Métriques OTel, dimensions sans PII ni contenu de prompt | Observabilité ne doit pas devenir une fuite (privacy par design) | Accepté |
| ML3-005 | Actions workflow en **liste blanche** + approbation humaine obligatoire pour opérations sensibles | Aucune exécution de code arbitraire ; l'IA ne bypass jamais l'approbation | Accepté |
| ML3-006 | Migrations additives uniquement ; pas de `Down()` destructif | Préservation des données (contrainte racine) | Accepté |
| ML3-007 | Modèle NVIDIA laissé configurable (`Assistant:NvidiaModeleChat`) ; alignement `nemotron-3.5-bolt-e4b` **par configuration** à la pose des clés, pas en dur | Évite de casser la config validée ; audit Phase 0 : URL `/v1` correcte | Accepté |
| ML3-008 | Évaluation recommandations par dataset connu en tests ; aucune revendication de qualité sans mesure | Honnêteté de preuve (prompt 2.4/2.6) | Accepté |

Références antérieures : ADR 0001–0015 du dépôt restent autoritaires.

## DEC-2026-12-13-01 — Convergence du moteur de recommandations

**Contexte.** Deux implémentations du moteur hybride ont été produites en parallèle :
(A) `RecommandationAvanceeService` + `ScoringRecommandation` + endpoints `/api/recommandations/*`
(ADR 0018, nommage français, v1 sans nouvelles tables — feedback au journal d'audit) et
(B) une implémentation locale (`RecommendationsHybrideService`, entités `Recommendation`/`RecommendationFeedback`,
repositories EF, initializer SQLite, options anglaises).

**Décision.** Retenir **(A)** comme implémentation de référence (plus complète : endpoints
authentifiés/publics, ADR publié, contrats `Resultat<>`, QA effectuable immédiatement) et retirer
**(B)** en tant que doublon. La persistance dédiée (tables + instantanés) reste **reportée en 2b**
conformément à ADR 0018 §6 ; les tests QA du scoring pur sont conservés comme filet de régression.

**Conséquences.** Endpoint public `GET /api/recommandations/tendance` + `/similaires/{id}` ;
feedback journalisé (audit) ; dé-dup des recommandations reportée en 2b avec la persistance ;
tout futur travail sur les recommandations part de (A).
