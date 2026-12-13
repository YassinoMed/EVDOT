---
titre: Organisation du catalogue
audience: personnel
type: processus
mots-cles: catalogue, livre, auteur, catégorie, créer, modifier, suppression
source-ui: /gestion/livres
---

# Organisation du catalogue

## Les trois entités de base

1. **Livre** : le document catalogue (titre, ISBN, résumé, année, exemplaires),
   rattaché à **un auteur** et **une catégorie** obligatoires.
2. **Auteur** : nom, prénom, biographie facultative ; plusieurs livres peuvent
   partager le même auteur.
3. **Catégorie** : intitulé **unique** (deux catégories ne peuvent pas porter le
   même libellé).

## Créer et modifier

L'espace de gestion (`/gestion/livres`, `/gestion/auteurs`, `/gestion/categories`)
permet de créer, modifier et supprimer ces entités. Le titre fait entre 2 et 200
caractères ; le résumé, 1000 caractères maximum.

## Suppression protégée

- Un **auteur** rattaché à des livres ne peut pas être supprimé (409
  `element-lie`).
- Une **catégorie** rattachée à des livres ne peut pas être supprimée.
- Un **livre** lié à des emprunts ne peut pas être supprimé (409 `livre-lie`) :
  l'historique de prêt doit rester fidèle. Réduisez plutôt le nombre d'exemplaires.

## Stock et disponibilité

Le nombre d'exemplaires et le nombre disponibles sont contrôlés par des contraintes
en base : le disponible ne peut jamais être négatif ni dépasser le total. Toute
opération incohérente (par exemple réduire le stock sous les emprunts actifs) est
refusée avec le détail de l'erreur.
