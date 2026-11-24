# Boucle TDD (max 4 cycles par étape)
1. **ROUGE** — écrire le test (prompt 04) ; l'exécuter ; vérifier l'échec **pour la bonne raison**.
2. **VERT** — code minimal ; exécuter ; seul ce test passe de rouge à vert.
3. **REFACTOR** — nettoyer sans changer le comportement ; tests toujours verts.
4. **COMMIT** — `test:` puis `feat:`/`refactor:`.
**Sortie** : test vert, aucun test rouge ailleurs, pas de duplication évidente.
**Anti-patterns** : écrire le code avant le test ; adapter le test à la sortie observée sans comprendre ; test qui passe d'emblée (suspect).
