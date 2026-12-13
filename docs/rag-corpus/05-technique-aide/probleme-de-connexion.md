---
titre: Problèmes de connexion à l'application
audience: membre
type: aide
mots-cles: connexion, erreur, cookie, session, recharge, dépannage
source-ui: /connexion
---

# Problèmes de connexion à l'application

## « Identifiants invalides »

- Vérifiez l'e-mail (faute de frappe, autre adresse) et le mot de passe.
- Après **5 échecs**, le compte est verrouillé **15 minutes** : le message reste
  le même pendant le verrouillage, attendez puis réessayez.
- Si la **double authentification** est active, le formulaire demande un code à
  6 chiffres : utilisez votre application d'authentification.

## « Impossible de contacter le service de connexion »

Ce message indique un échec de communication avec le service, pas une erreur
d'identifiants :

1. **Rechargez la page** (F5) puis réessayez — la cause la plus fréquente est un
   chargement incomplet de l'application dans le navigateur.
2. Vérifiez votre connexion réseau.
3. Si l'erreur persiste, le service est momentanément indisponible : réessayez
   quelques minutes plus tard.

## Session qui se déconnecte

La session repose sur un cookie sécurisé lié à l'adresse du site. Une session
n'est pas partagée entre navigateurs ou appareils ; la déconnexion du menu
utilisateur clôt la session sur cet appareil.

## Rester bloqué ?

- Essayez un autre navigateur ou une fenêtre privée (élimine les extensions).
- Effacez les cookies du site puis reconnectez-vous.
- En dernier recours, contactez le personnel : le journal d'audit côté serveur
  permet de diagnostiquer sans jamais lire vos mots de passe.
