---
titre: FAQ — Questions fréquentes du personnel
audience: personnel
type: faq
mots-cles: FAQ, personnel, bibliothécaire, admin, gestion, import, sauvegarde
source-ui: /
---

# FAQ — Questions fréquentes du personnel

## Catalogue

**Comment ajouter 200 livres d'un coup ?**
Préparez un CSV et passez par `/gestion/import` : validation ligne à ligne,
rapport d'erreurs détaillé. Testez d'abord sur un petit fichier.

**Puis-je supprimer un livre déjà emprunté ?**
Non (409 `livre-lie`) : l'historique doit rester fidèle. Réduisez le nombre
d'exemplaires ou retirez les exemplaires non empruntés.

**Deux catégories peuvent-elles avoir le même nom ?**
Non : le libellé de catégorie est unique.

## Circulation

**Un membre veut prolonger mais une réservation attend.**
Refus automatique (409 `reservation-en-attente`) : la file d'attente prime.

**Comment gérer un livre perdu ?**
Depuis l'inventaire : déclarez l'exemplaire « perdu » ; remise en service possible
s'il réapparaît. Le stock du livre est recalculé pour rester cohérent.

## Comptes et sécurité

**Un compte est verrouillé après des échecs de connexion.**
Verrouillage automatique de 15 minutes après 5 échecs ; il se lève seul. La
désactivation/réactivation reste une décision d'administrateur (`/admin/utilisateurs`).

**Qui a modifié le rôle de cet utilisateur ?**
Le journal d'audit (`/admin/audit`) trace mutations, auteurs, IP et statuts.

## Exploitation

**Comment faire une sauvegarde avant une opération sensible ?**
`/admin/maintenance` (rôle Admin) : création et liste des sauvegardes ; exportez
une copie hors machine.

**L'assistant IA répond « indisponible ».**
Les fournisseurs d'IA sont injoignables ou non configurés (503). Ce n'est ni une
panne de données ni un problème de compte ; réessayez plus tard. Les quotas
(100 questions/24 h) peuvent aussi expliquer un refus (429).

**Les amendes sont-elles encaissées en ligne ?**
Non : le paiement enregistré (`/amendes`) fait foi, l'encaissement réel se fait
en médiathèque. Les paiements en ligne réels sont une évolution prévue.
