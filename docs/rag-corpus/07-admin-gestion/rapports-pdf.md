---
titre: Rapports PDF
audience: personnel
type: service
mots-cles: PDF, rapport, emprunts, amendes, export, impression
source-ui: /gestion/tableau-de-bord
---

# Rapports PDF

## Rapports disponibles

Deux rapports imprimables sont générés par le serveur (endpoint
`/api/rapports/...`, réservé au personnel) :

1. **Rapport des emprunts** : emprunts en cours et en retard, dates prévues,
   état du stock.
2. **Rapport des amendes** : amendes émises, payées, en cours.

## Génération technique

Les PDF sont produits par un générateur **interne** (aucune dépendance externe
ajoutée au projet, conformément à la règle de sobriété de dépendances) : mise en
page simple, titres, tableaux, pagination.

## Usages

- Édition du registre pour réunion ou archive papier.
- Affichage en salle (retards du jour, rappels).
- Pièce jointe à un courrier de relance.

## Bonnes pratiques

- Les rapports contiennent des données d'exploitation : ne les diffusez pas
  publiquement (le PDF d'emprunts est nominatif ; l'agrégation anonyme reste la
  règle pour toute diffusion large).
- Régénérez à la demande plutôt que de conserver des copies datées.
