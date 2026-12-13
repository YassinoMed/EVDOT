---
titre: Réservations de livres
audience: membre
type: regle
mots-cles: réservation, file d'attente, FIFO, retrait, 3 jours, 3 réservations
source-ui: /reservations
---

# Réservations de livres

## À quoi sert une réservation ?

Quand aucun exemplaire d'un livre n'est disponible, la réservation place le membre
dans la **file d'attente** du livre. Dès qu'un exemplaire revient, le premier membre
de la file est notifié.

## Règles principales

1. **3 réservations actives maximum** par membre (erreur 409 `limite-reservations`).
2. **Une seule réservation active par livre** et par membre.
3. On ne peut pas réserver un livre **qu'on est en train d'emprunter**.
4. La file est traitée dans l'**ordre d'arrivée** (FIFO).

## Mise à disposition et retrait

Quand un exemplaire devient disponible, la réservation passe à l'état
« disponible » avec une **fenêtre de retrait de 3 jours**. Le membre reçoit une
notification avec la date limite. Passé ce délai sans retrait, la réservation
**expire** et le livre passe au membre suivant de la file.

## Annulation

Le membre peut annuler sa réservation à tout moment depuis « Mes réservations »
(`/reservations`). L'annulation fait progresser la file : le membre suivant est
immédiatement notifié si un exemplaire est disponible.

## Emprunter un livre réservé

Le membre dont la réservation est « disponible » emprunte normalement le livre :
son emprunt clôt automatiquement la réservation (état « honorée »).
