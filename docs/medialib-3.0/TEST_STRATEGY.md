# TEST_STRATEGY — MediaLib 3.0

**Date :** 2026-12-13 · Baseline de référence (13 déc.) : **267 verts / 0 échec / 6 E2E ignorés** — build strict 0/0, format propre, scan vulnérabilités vide.

## 1. Familles et cibles

| Famille | Cadre | Couverture 3.0 |
|---|---|---|
| Unitaires Domain/Application | xunit + Shouldly + fakes (pattern `Fakes/`) | scoring hybride (normalisation, signaux manquants, cold-start, anti-répétition), validation de graphes de workflow, explications, quotas |
| Intégration API | `SqliteApiFactory` (+ Testcontainers SQL Server) | endpoints reco/workflows, autorisation par rôle, idempotence de l'outbox, courses de concurrence (patron `CirculationConcurrenceTests`) |
| Architecture | NetArchTest | frontières des 4 nouveaux modules (Application ⊄ Infrastructure, Features ⊄ DbContext…) |
| Composants | bUnit | sections UI reco, éditeur de workflow (rendu, états vides/erreur/chargement) |
| E2E Playwright | gated `E2E_BASE_URL` | parcours du prompt : connexion → catalogue → reco → feedback ; admin crée/active/exécute/inspecte un workflow ; événements de sécurité et observabilité visibles |

## 2. Règles

1. Tout correctif vient après un test qui échoue (pattern déjà appliqué : favoris doublons, rang FIFO).
2. **Jamais** affaiblir un test existant ; la baseline 267 ne peut que croître.
3. Les E2E ignorés sans serveur restent `Skip` explicites (jamais simulés) ; prévoir un job CI démarrant l'app.
4. Tests de performance : phase dédiée, environnement documenté, comparaisons avant/après seulement.
5. Éval reco : dataset de test construit + Precision@K/NDCG/coverage calculés et archivés — aucun claim de qualité sans mesure.
