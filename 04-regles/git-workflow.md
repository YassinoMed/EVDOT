# Workflow Git
- Branches : `main` (toujours vert) ← `feat/<id-story>-court`, `fix/...`, `chore/...`.
- Commits : Conventional Commits (`feat(livres): ...`, `test(emprunts): ...`, `docs(adr): ...`). Un commit = une intention.
- Séquence TDD visible : `test:` (rouge) → `feat:` (vert) → `refactor:`.
- PR (même en solo) : description = story, ADR liés, preuve (sortie de `verify`), captures si UI.
- Pas de merge si `verify` échoue. Squash interdit sur les branches de phase pour préserver l'historique TDD (au choix du binôme).
- Tags : `phase-0` … `phase-4` à chaque gate.
