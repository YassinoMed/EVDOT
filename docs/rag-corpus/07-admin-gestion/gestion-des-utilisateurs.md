---
titre: Gestion des utilisateurs et des rôles
audience: administrateur
type: processus
mots-cles: utilisateurs, rôles, membre, bibliothécaire, admin, désactivation
source-ui: /admin/utilisateurs
---

# Gestion des utilisateurs et des rôles

## Les trois rôles

| Rôle | Accès |
|---|---|
| **Membre** | Catalogue, emprunts, réservations, favoris, avis, notifications, assistant |
| **Bibliothécaire** | Tout le membre + gestion du catalogue, des exemplaires, des emprunts, des amendes, de la modération, des rapports et du journal d'audit |
| **Admin** | Tout le bibliothécaire + gestion des utilisateurs, des rôles, des sauvegardes et de la configuration |

Les politiques d'autorisation (`PeutEmprunter`, `PeutGererCatalogue`, `EstAdmin`)
sont appliquées côté **serveur** sur chaque endpoint, pas seulement dans l'interface.

## Changer le rôle d'un utilisateur

Depuis `/admin/utilisateurs` : sélectionnez l'utilisateur puis le rôle. La
nouvelle connexion (jeton) porte immédiatement le rôle mis à jour. Le changement
est tracé dans le journal d'audit.

## Désactiver et réactiver

- La **désactivation** empêche la connexion et **révoque tous les jetons de
  rafraîchissement** du compte : les sessions ne survivent pas.
- La **réactivation** restaure l'accès normal.
- Un compte désactivé ne peut pas emprunter ; les réponses restent génériques
  pour ne pas divulguer l'état du compte.

## Verrouillage automatique

Après **5 échecs de connexion**, le compte est verrouillé **15 minutes**
automatiquement — sans intervention de l'administrateur. La gestion des
tentatives reste dans le journal d'audit.
