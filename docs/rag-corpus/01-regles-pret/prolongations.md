---
titre: Prolongations d'emprunt
audience: membre
type: regle
mots-cles: prolongation, renouvellement, 2 fois, retard, réservation en attente
source-ui: /emprunts/mes-emprunts
---

# Prolongations d'emprunt

## Principe

Un emprunt peut être **prolongé 2 fois au maximum**. Chaque prolongation ajoute la
durée standard (21 jours) à partir de la date de retour prévue en cours.

## Conditions de refus

La prolongation est refusée (erreur 409) dans trois cas :

1. **L'emprunt est en retard** : il faut d'abord rapporter le document. Une amende
   de retard sera enregistrée au retour.
2. **Les 2 prolongations sont déjà utilisées** : le compteur de la fiche d'emprunt
   affiche le nombre restant.
3. **Une réservation est en attente sur ce livre** : un autre membre attend le
   document, la file d'attente prime sur la prolongation (erreur
   `reservation-en-attente`).

## Comment prolonger ?

Depuis « Mes emprunts », ouvrez l'emprunt concerné et utilisez l'action de
prolongation. La nouvelle date de retour prévue est immédiatement visible.

## Cas particuliers

- Le personnel de la médiathèque peut prolonger au nom d'un membre depuis l'espace
  de gestion (« Suivi des emprunts »), dans la limite des mêmes règles.
- Un livre réservé par le membre lui-même n'empêche pas sa prolongation : le blocage
  ne concerne que les réservations **d'autres membres** en attente.
