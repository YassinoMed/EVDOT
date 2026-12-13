---
titre: Durées et limites d'emprunt
audience: membre
type: regle
mots-cles: emprunt, durée, limite, 21 jours, 5 emprunts, quota
source-ui: /emprunts/mes-emprunts
---

# Durées et limites d'emprunt

## Durée d'un emprunt

Un emprunt dure **21 jours** exactement. La date de retour prévue est fixée le jour
de l'emprunt et ne dépend pas du jour de la semaine.

## Nombre d'emprunts simultanés

Un membre peut avoir au maximum **5 emprunts en cours** en même temps. Au-delà,
la demande est refusée avec l'erreur « limite d'emprunts atteinte » (code 409
`limite-emprunts`). Un emprunt rendu libère immédiatement une place.

## Disponibilité

On ne peut emprunter qu'un livre ayant au moins un exemplaire disponible. La
disponibilité affichée dans le catalogue est décomptée à chaque emprunt et
remise à jour à chaque retour. Si aucun exemplaire n'est disponible, utilisez la
**réservation** (voir le document « Réservations »).

## Comptes concernés

Les règles s'appliquent aux membres. Les comptes désactivés ou verrouillés ne
peuvent pas emprunter : la réponse est volontairement générique (identifiants
invalides) afin de ne pas révéler l'état d'un compte à un tiers.

## Où voir mes emprunts ?

La page « Mes emprunts » (`/emprunts/mes-emprunts`) liste vos emprunts en cours
et passés, avec la date de retour prévue, le retard éventuel et le nombre de
prolongations déjà utilisées.
