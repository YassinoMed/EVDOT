# Suivi des phases (phase-tracker)

Dernière mise à jour : 2026-12-12 · Branche `main` · HEAD `09a9eba` · **aucun commit effectué par cette mission**

| Phase | Contenu | Statut | Preuve / livrable |
|---|---|---|---|
| **P0 — Audit** | Structure, 24 routes, composants, clients, BFF, CSS/JS, tests, sécurité | ✅ **PASS (G1)** | `audit.md`, `frontend-inventory.md`, `security-audit.md`, `api-integration-matrix.md` ; baseline build 0/0 + 42 tests verts, 3 E2E ignorés (gated) |
| **P1 — Écarts & architecture** | matrice domaines, classification, décisions A1-A11, plan V1-V6 | ✅ **PASS (G2)** | `architecture.md`, `implementation-plan.md`, `risk-register.md` (ce fichier pour le suivi) |
| P2 — Design system | tokens complétés + docs | ⬜ à faire | `design-system.md` |
| P3 — Shell | header, toasts, pagination unifiée, recherche globale, cloche polling | ⬜ à faire | composants + bUnit |
| P4 — Public | accueil, catalogue, détail, auth | ⬜ à faire | — |
| P5 — Membre | dashboard, mes avis (+ endpoint), amendes wording | ⬜ à faire | — |
| P6 — Personnel | file réservations, suivi, inventaire, modération | ⬜ à faire | — |
| P7 — Admin | statut système, détail audit, protection serveur | ⬜ à faire | — |
| P8 — Composants | bibliothèque finale + doc | ⬜ à faire | `component-library.md` |
| P9 — Accessibilité | audit axe 3 breakpoints, contrastes, correctifs | ⬜ à faire | rapports axe |
| P10 — Performance | annulations, lazy, dispose, purge CSS | ⬜ à faire | mesures |
| P11 — Sécurité | re-vérification matrice + correctifs S1/S2 | ⬜ à faire | `security-audit.md` mis à jour |
| P12 — Tests | bUnit étendu + E2E réels multi-rôles | ⬜ à faire | `testing-strategy.md` |
| P13 — Rapport final | build release + rapport | ⬜ à faire | `final-report.md` |

## Journal des vérifications

- 2026-12-12 — G0 ✅ : branche `main`, état initial `.DS_Store` seul ; pas de remote ; aucune opération destructive exécutée.
- 2026-12-12 — G1 ✅ : audit terminé, inventaire exhaustif (24 routes, 6 composants, 19 fichiers clients, 2 modules JS), baseline : **build 0 erreur/0 warning, 42 tests verts, 0 échec préexistant**.
- 2026-12-12 — **G1 (maj)** : travail utilisateur concurrent détecté pendant l'audit (couche motion GSAP/Lenis vendored, app.css 3 243 l., Accueil cinématique) — **préservé**, re-baseline exécutée avec ce travail : build 0/0, toutes suites vertes. V1/V2 s'aligneront sur cette couche (R13).
- 2026-12-12 — G2 ✅ : architecture cible + plan V1→V6 validés ; 1 seul ajout backend prévu (`GET /api/avis/moi`) + 1 correction de garde serveur à vérifier (S2).
