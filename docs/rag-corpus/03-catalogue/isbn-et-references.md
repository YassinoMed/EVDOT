---
titre: ISBN et références bibliographiques
audience: personnel
type: regle
mots-cles: ISBN, ISBN-10, ISBN-13, clé de contrôle, unicité, normalisation
source-ui: /gestion/livres
---

# ISBN et références bibliographiques

## Validation

L'ISBN d'un livre est un **objet de valeur** validé à la saisie :

- Formats acceptés : **ISBN-10** ou **ISBN-13**, chiffres uniquement après
  normalisation (tirets et espaces retirés automatiquement).
- **Clé de contrôle vérifiée** : un ISBN dont la clé est invalide est refusé
  (`isbn-invalide`).
- Champ obligatoire : la création sans ISBN est refusée (`isbn-requis`).

## Unicité

Un ISBN ne peut être utilisé que par **un seul livre** du catalogue : l'unicité
est garantie par un index unique en base (`UX_Livres_Isbn`). La création ou la
modification d'un livre avec un ISBN déjà pris renvoie 409 `isbn-duplique`.

## Bonnes pratiques de saisie

1. Recopiez l'ISBN depuis la page de copyright ou le code à barres du document.
2. Les tirets sont acceptés et retirés automatiquement.
3. En cas d'ISBN-10 ancien, conservez-le tel quel : les deux formats sont valides.
4. Un changement d'ISBN (réédition) se traite comme un **nouveau livre**, ou une
   modification si le document est le même — l'unicité reste la garde-fou.

## Niveau bibliographique

Aujourd'hui l'ISBN est porté par le livre du catalogue. La distinction
œuvre/édition (plusieurs ISBN pour une même œuvre) est une évolution prévue du
modèle bibliographique.
