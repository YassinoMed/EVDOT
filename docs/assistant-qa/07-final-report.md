# Assistant QA — Phase 8 : rapport final

- **Date** : 2026-12-13.
- **Périmètre** : interface de QA du RAG — espace membre `/assistant`, banc d'essai administrateur `/admin/assistant/qa`, composants conversationnels, rendu Markdown sûr, gestion explicite des erreurs, accessibilité et responsive.
- **Documents frères** : `01-audit.md`, `02-architecture.md`, `03-plan.md`, `04-implementation.md`, `05-tests.md`, `06-security-review.md`, ADR 0016.

---

## 1. Bilan en une page

| Axe | État |
|---|---|
| Expérience membre `/assistant` | Livrée : saisie clavier, compteur 2 000, historique, suppression confirmée, citations, suggestions, signalement, reprise manuelle après échec. |
| Banc d'essai admin `/admin/assistant/qa` | Livré : métriques réelles (fournisseur, modèle, latence, jetons), qualité des citations, presets d'injection, historique de session, limites affichées sans simulation. |
| Rendu du modèle | Markdown borné rendu en composants Razor ; HTML brut jamais interprété ; citations validées côté serveur ; marqueurs inconnus inertes. |
| Sécurité | Aucun secret, prompt, pile ou trace exposés ; whitelist de liens ; `rel="noopener"` ; aucune dépendance nouvelle ; revue en `06-security-review.md` (0 critique, 0 élevé). |
| Accessibilité | `role="log"`, `aria-live`, `aria-busy`, `role="status"`, focus visible, retours de focus, `prefers-reduced-motion`, thèmes par tokens. |
| Tests | 305 tests non-E2E verts (build strict, format) ; E2E 5/6 sur la dernière exécution stable — le sixième a été bloqué par la dégradation externe du fournisseur LLM, depuis levée par changement de modèle. |
| Backend RAG | Non dupliqué, non modifié : `AssistantRetriever`, `AssistantContextBuilder`, `AssistantProviderRouter`, `AssistantIndexer` inchangés. |

## 2. Livrables

- **Code** : 10 composants Razor requis + parseur/politique/mapper/erreurs, pages membre et admin, `wwwroot/js/assistant.js`, bloc CSS dédié, DTO additifs (`Modele`, `JetonsEntree`, `JetonsSortie`, `LatenceMs`) mappés dans `AssistantService`. Détail complet dans `04-implementation.md`.
- **Tests** : `AssistantMarkdownTests` (15), `AssistantComponentsTests` (17), `AssistantApiTests` (4), `AssistantPagesTests` (4), intégration API (10 dont 400/409/429/503), E2E membre clavier/compteur. Baseline bUnit réparée sans rien désactiver.
- **Décisions** : ADR 0016 (Markdown interne, DTO additifs, admin QA sur routes existantes, reprise manuelle).
- **Journal** : entrée du 2026-12-13 dans `08-resultats/journal.md`.

## 3. Vérification exécutée

| Commande | Résultat |
|---|---|
| `dotnet build -warnaserror` | 0 avertissement, 0 erreur |
| `dotnet test --no-build` (hors E2E) | 305 réussis, 0 échec, 6 E2E ignorés (gated) |
| `dotnet format --verify-no-changes` | exit 0 |
| `./07-dev/verify.sh` | exit 0 |
| E2E (`E2E_BASE_URL`) | 5 réussis / 6 sur la dernière exécution stable (blocage fournisseur alors dégradé, §4) |

Détail : Domain 18, Application 162, Arch 11, API intégration 42, Web (bUnit) 72, E2E gated 6. Les compteurs intègrent le travail parallèle mené dans la même arborescence (profil, RAG « live », routeur d'embeddings) ; les suites du périmètre assistant (bUnit composants/parseur/API, intégration 400/409/429/503, E2E clavier/compteur) sont toutes vertes.

## 4. Limites connues et points ouverts

1. **Fournisseur LLM (externe)** : lors de la première exécution E2E du test d'auto-scroll, le modèle configuré (`nemotron-3.5-bolt-e4b`) renvoyait 410 puis 400 « DEGRADED function cannot be invoked » ; l'application répondait alors 503 `assistant-indisponible` avec un état d'erreur explicite — comportement conforme. Le modèle a depuis été remplacé (`lightning-30b-a3b`, HTTP 200 vérifié) ; il reste à ré-exécuter le test sur ce modèle. Aucun résultat n'est simulé.
2. **Évolutions backend documentées, non simulées** : forçage lexical/fallback, scores séparés vectoriel/lexical, persistance des évaluations admin, routes `/auteurs/{id}` et `/categories/{id}` émises par l'indexeur (rejets côté UI, jamais cliquables).
3. **Vérifications manuelles restantes** : revue visuelle 320/768/1 440 px, axe + lecteur d'écran, parcours admin avec fournisseur réel, test de charge.
4. **Instabilité E2E résiduelle** : la suite complète reste sensible au démarrage à froid (base vierge) ; hors du gate `verify.sh` par convention.

## 5. Ce que ce livrable ne fait pas

- Aucun endpoint inventé, aucune clé ou prompt exposé, aucune conversation d'autrui accessible.
- Aucun retry automatique de génération : la reprise est un geste explicite de l'utilisateur.
- Aucune dépendance ajoutée ; aucun test désactivé ; aucun avertissement neutralisé.
- Aucun commit ni push : l'arbre de travail reste intact pour revue.

## 6. Conclusion

Les six phases implémentatives du plan sont réalisées et vérifiées : le parcours membre est complet et sûr, le banc admin observe sans simuler, la surface d'attaque ajoutée est minimale et testée, et les limites (fournisseur dégradé, évolutions backend, vérifications manuelles) sont documentées plutôt que masquées. La reprise après rétablissement du fournisseur se résume à ré-exécuter la suite E2E.
