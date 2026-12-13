---
titre: Confidentialité et données de l'assistant
audience: membre
type: regle
mots-cles: confidentialité, vie privée, données, index, conversation, admin
source-ui: /assistant
---

# Confidentialité et données de l'assistant

## Ce qui est indexé

L'index de recherche contient **uniquement le catalogue public** : livres, auteurs,
catégories. Aucune donnée personnelle n'est jamais indexée ni vectorisée.

## Vos données personnelles

Vos emprunts, réservations, favoris, amendes et statistiques sont **injectés à la
volée dans vos seules conversations** (section [P1] du contexte). Ils :

- ne quittent pas votre propre conversation,
- ne sont pas visibles des autres membres,
- ne sont pas fournis à l'administration nominativement.

## Vos conversations

Les conversations sont **privées** : seul vous y accède (toute tentative d'accès
par un autre compte renvoie « introuvable », jamais « interdit », pour ne pas
révéler l'existence d'une conversation). Vous pouvez **supprimer** une
conversation ; elle disparaît avec ses messages.

## Ce que l'administration voit

Les administrateurs ne voient **jamais le contenu** des conversations. Ils
consultent des **métriques agrégées** (volumes, latences, fournisseurs utilisés)
et les **signalements** rédigés par les utilisateurs — jamais les messages.

## Ce que les fournisseurs d'IA reçoivent

Le contexte construit pour répondre (question + extraits publics + votre section
personnelle) est transmis au fournisseur choisi pour **générer la réponse**.
Aucun secret, aucun mot de passe, aucune clé n'y figure. Les fournisseurs sont
des services tiers (voir « Limites de l'assistant » pour l'état de
disponibilité).
