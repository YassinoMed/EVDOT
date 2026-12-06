# ADR 0009 — Suppression de livre et historique
- **Statut** : Accepté
## Question
Que faire d'un livre ayant des emprunts historiques ?
## Décision
Un auteur ou une catégorie lié à au moins un livre ne peut pas être supprimé (`409 element-lie`). Un livre ayant au moins un emprunt, y compris rendu, ne peut pas être supprimé (`409 livre-lie`). Aucun historique n'est supprimé en cascade.
## Conséquences
L'historique reste exploitable et les clés étrangères sont configurées en `Restrict`. Une suppression logique pourra être proposée dans une décision ultérieure si le besoin apparaît.
## Vérification
Tests d'intégration nommés couvrant les suppressions liées et les suppressions libres.
