---
titre: Inscription et connexion
audience: membre
type: service
mots-cles: inscription, connexion, compte, e-mail, mot de passe, verrouillage
source-ui: /inscription
---

# Inscription et connexion

## Créer un compte

Depuis `/inscription` : indiquez votre e-mail, un mot de passe et vos nom et
prénom. Le nouveau compte reçoit automatiquement le rôle **Membre**. Si l'e-mail
existe déjà, le service le signale (409) pour permettre la connexion ou la
récupération auprès du personnel.

## Politique de mot de passe

- **8 caractères minimum**, avec au moins une **majuscule** et un **chiffre**.
- Le mot de passe est vérifié contre la base des **fuites de données publiques**
  (service « Have I Been Pwned », sans jamais transmettre votre mot de passe
  complet) : un mot de passe compromis est refusé.

## Se connecter

Depuis `/connexion` : e-mail + mot de passe. Après **5 tentatives échouées**, le
compte est **verrouillé 15 minutes** ; le message d'erreur reste générique
(« identifiants invalides ») que le mot de passe soit faux ou le compte verrouillé.

## Sécurité de la session

La connexion ne dépose **jamais** le jeton d'accès dans le navigateur : la session
passe par un **cookie HttpOnly** géré par l'application (protection anti-CSRF
incluse). La déconnexion (`/connexion` → menu utilisateur) invalide tous les
jetons côté serveur.

## Dépannage

Voir les documents « Mot de passe », « Double authentification » et
« Problème de connexion » dans l'aide technique.
