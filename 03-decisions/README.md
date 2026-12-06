# Décisions d'architecture (ADR)
Format : `NNNN-titre-court.md` d'après `_modele.md`. Statuts : Proposé · Accepté · Remplacé par NNNN · Rejeté.
Un ADR est **immuable** une fois accepté : on le remplace, on ne le réécrit pas.

| N° | Titre | Statut |
|---|---|---|
| 0001 | Monolithe modulaire + Clean Architecture allégée | Accepté |
| 0002 | Minimal APIs en tranches verticales | Accepté |
| 0003 | Pas de MediatR : handlers/services explicites | Accepté |
| 0004 | JWT court + refresh token opaque rotatif haché | Accepté |
| 0005 | BFF avec cookie HttpOnly pour Blazor | Accepté |
| 0006 | Blazor Web App en rendu Auto | Accepté |
| 0007 | Base de données et stratégie de tests d'intégration | Accepté |
| 0008 | Validation : DataAnnotations natives (+ FluentValidation si règles complexes) | Accepté |
| 0009 | Suppression et historique des emprunts | Accepté |
| 0010 | Désactivation de compte | Accepté |
| 0011 | Bootstrap EF Core par provider | Accepté |
| 0012 | Fonctionnalités étendues (réservations, amendes, 2FA, audit, FTS5…) | Accepté |
