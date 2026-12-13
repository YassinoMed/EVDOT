---
titre: Mon profil (modifier ses informations)
audience: membre
type: service
mots-cles: profil, informations, e-mail, nom, prénom, modifier, compte, mon profil
source-ui: /profil
---

# Mon profil

Depuis `/profil` (« Mon profil » dans le menu), vous modifiez vos **informations
personnelles** : adresse e-mail, nom et prénom.

## Règles

- L'**e-mail est obligatoire** et doit être valide ; s'il est déjà utilisé par un
  autre compte, la modification est refusée (409) avec un message explicite.
- Le nom et le prénom sont facultatifs (100 caractères maximum chacun).
- L'e-mail sert aussi d'**identifiant de connexion** : après modification, utilisez
  la nouvelle adresse pour vous connecter. La session en cours reste active.

## Liens utiles

- Mot de passe et double authentification : `/profil/securite`.
- Activité de lecture : `/profil/statistiques`.
