# Stratégie de tests
| Niveau | Outils | Cible | Seuil |
|---|---|---|---|
| Unitaire domaine | xUnit, FluentAssertions/Shouldly | Invariants R1–R8 | 100 % des règles nommées |
| Application | xUnit + fakes (`FakeTimeProvider`) | Services | ≥ 80 % |
| Intégration API | `WebApplicationFactory` + Testcontainers | Chaque endpoint, codes HTTP, ProblemDetails | tous les endpoints |
| Autorisation | Tests paramétrés rôle × endpoint | Matrice complète | 100 % |
| Concurrence | N tâches parallèles | Double emprunt impossible | présent |
| Contrat | Snapshot OpenAPI | Dérive de contrat | présent |
| Architecture | NetArchTest/ArchUnitNET | Dépendances de couches | présent |
| Composants | bUnit | Formulaires, AuthorizeView, menu par rôle | composants clés |
| E2E | Playwright (.NET) | Parcours visiteur→emprunt→retour | 1 parcours nominal + 1 refus |

Règles : nommage `Methode_Condition_Resultat`, un test = une raison d'échouer, pas de dépendance à l'heure réelle, données via builders, tests isolés (base recréée par fixture/Respawn).
