---
titre: Exemplaires physiques et leurs états
audience: personnel
type: regle
mots-cles: exemplaire, code-barres, état, perdu, endommagé, retiré, inventaire
source-ui: /gestion/inventaire
---

# Exemplaires physiques et leurs états

## Le modèle

Chaque livre du catalogue possède un **nombre d'exemplaires** ; chaque exemplaire
physique est identifié par un **code-barres unique** et possède un état. La
disponibilité d'un livre se déduit de ses exemplaires et de ses emprunts en cours.

## États d'un exemplaire

| État | Signification |
|---|---|
| Disponible | En rayon, prêt à être emprunté |
| Emprunté | Sorti, rattaché à un emprunt en cours |
| Réservé | Mis de côté pour un retrait de réservation |
| Perdu | Déclaré perdu (ex. non rendu) |
| Endommagé | En attente de réparation ou retiré du circuit |
| Retiré | Sorti définitivement du fonds (désherbe) |

## Transitions contrôlées

Les changements d'état sont contrôlés par des règles métier : un exemplaire
emprunté ne peut pas être retiré du fonds, un exemplaire perdu est restauré par
« remise en service » s'il réapparaît. Toute transition interdite renvoie une
erreur 409 explicite.

## Gestion depuis l'interface

L'espace « Inventaire » (`/gestion/inventaire`) permet au personnel de créer,
modifier et retirer des exemplaires, de consulter l'emplacement et de suivre
l'historique. Le code-barres doit rester unique : un doublon est refusé.

## Liens avec les autres règles

- Un emprunt affecte automatiquement un exemplaire disponible quand il en existe un.
- Un exemplaire perdu n'est plus proposé à l'emprunt ; le compteur de disponibilité
  du livre est recalculé pour rester cohérent (jamais négatif, jamais supérieur au
  nombre total d'exemplaires).
