---
titre: Tableau de bord du personnel
audience: personnel
type: service
mots-cles: tableau de bord, statistiques, gestion, indicateurs
source-ui: /gestion/tableau-de-bord
---

# Tableau de bord du personnel

## À quoi il sert

`/gestion/tableau-de-bord` réunit les indicateurs quotidiens de la médiathèque :
catalogue, circulation, retards et activité, calculés côté serveur avec
pagination et bornes.

## Ce qu'on y trouve

- **Catalogue** : nombre de livres, d'auteurs, de catégories, d'exemplaires.
- **Circulation** : emprunts en cours, emprunts en retard, retours récents.
- **Réservations** : files d'attente actives par livre.
- **Amendes** : montant en cours et payé.

## Principe de lecture

Les chiffres sont des **vues en lecture seule** : aucune action n'est exécutée
depuis le tableau de bord. Chaque indicateur renvoie vers l'espace de gestion
correspondant (suivi des emprunts, amendes, réservations).

## Confidentialité

Les indicateurs sont **agrégés** : pas de liste nominative des emprunts en
retard depuis le tableau de bord — les fiches nominatives restent dans les
espaces de gestion dédiés, réservés au personnel autorisé.
