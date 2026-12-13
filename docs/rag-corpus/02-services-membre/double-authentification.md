---
titre: Double authentification (2FA)
audience: membre
type: service
mots-cles: 2FA, TOTP, double authentification, code, application d'authentification
source-ui: /profil/securite
---

# Double authentification (2FA)

## Principe

La double authentification ajoute un second facteur à la connexion : un **code à 6
chiffres** généré par une application d'authentification (TOTP, norme RFC 6238) —
par exemple Google Authenticator, Aegis, 1Password ou Authy.

## Activer la 2FA

1. Depuis `/profil/securite`, lancez « **Initier** » : un QR code (clé secrète)
   est généré pour votre compte.
2. Scannez-le avec votre application d'authentification.
3. Saisissez le code courant pour « **Activer** ». L'activation prend effet
   immédiatement.

## Se connecter avec la 2FA

À chaque connexion, après le mot de passe, le formulaire demande le code à 6
chiffres (champ à saisie numérique, compatible remplissage automatique
« one-time-code »). Un code invalide ou absent bloque la connexion.

## Désactiver

Depuis `/profil/securite` → « Désactiver ». La désactivation redonne une connexion
au seul mot de passe ; le secret TOTP est retiré du compte.

## Conseils

- Conservez un accès à votre application d'authentification en cas de changement
  de téléphone (sauvegarde exportable selon l'application choisie).
- En cas de perte de l'appareil d'authentification, contactez le personnel de la
  médiathèque.
