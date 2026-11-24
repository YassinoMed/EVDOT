# ADR 0003 — Pas de MediatR
- **Statut** : Accepté
## Contexte
Le pattern médiateur n'apporte pas de valeur ici ; MediatR est devenu commercial (vérifier la licence en vigueur).
## Décision
Services applicatifs explicites (`ILivreService`, `IEmpruntService`) exigés par l'énoncé ; décorateurs (Scrutor ou DI manuelle) si besoin transversal (logging, transaction).
## Conséquences
+ Zéro dépendance, navigation IDE directe · − pas de pipeline automatique (assumé).
