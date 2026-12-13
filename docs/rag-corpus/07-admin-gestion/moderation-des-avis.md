---
titre: Modération des avis
audience: personnel
type: processus
mots-cles: modération, avis, approuver, refuser, file d'attente
source-ui: /gestion/avis
---

# Modération des avis

## La file d'attente

`/gestion/avis` liste les avis **en attente de modération** : auteur, livre, note,
commentaire et date. Seuls les avis approuvés sont publics ; un avis en attente
n'apparaît ni dans la fiche du livre ni dans la note moyenne.

## Actions

- **Approuver** : l'avis devient public, la note moyenne du livre est recalculée.
- **Refuser** : l'avis n'est pas publié (motif facultatif conservé).

Un avis **déjà modéré** ne peut pas être re-traité (erreur 409
`avis-deja-modere`) : c'est une protection contre les doubles décisions.

## Règles de modération conseillées

- Approuver tout avis conforme (courtois, portant sur le livre).
- Refuser les contenus injurieux, publicitaires, hors sujet ou diffamatoires.
- Rester cohérent : les décisions sont tracées (modérateur, date) dans l'avis.

## Point de vigilance

Le refus ne supprime pas la possibilité pour le membre de réécrire : l'unicité
(1 avis par membre et par livre) reste en vigueur. Une correction exceptionnelle
d'un avis déjà modéré est une opération manuelle réservée à l'administrateur.
