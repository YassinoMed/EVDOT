---
titre: Favoris
audience: membre
type: service
mots-cles: favori, favoris, liste de souhaits, envie de lire
source-ui: /favoris
---

# Favoris

## À quoi servent les favoris ?

Les favoris constituent votre **liste personnelle d'envies de lecture** : ajoutez
un livre pour le retrouver facilement et le proposer à l'emprunt plus tard. La
liste est **privée** : elle n'est visible que de vous.

## Ajouter et retirer

- Depuis la fiche d'un livre ou le catalogue, utilisez l'action d'ajout aux favoris.
- L'ajout est **idempotent** : ajouter deux fois le même livre ne crée pas de
  doublon.
- Le retrait supprime le livre de votre liste ; vous pouvez le réajouter plus tard.

## Consulter

La page `/favoris` affiche la liste avec titre, auteur, catégorie, disponibilité
actuelle et date d'ajout. Un livre indisponible peut être **réservé** directement
depuis cette page.

## Bon à savoir

- Les favoris ne sont **pas** des réservations : ils ne bloquent pas l'exemplaire
  et ne créent pas de place dans la file d'attente.
- La liste n'a pas de limite ; gardez-la lisible en retirant les lectures faites.
