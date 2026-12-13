---
titre: Présentation de l'assistant IA
audience: membre
type: service
mots-cles: assistant, IA, RAG, questions, catalogue, aide
source-ui: /assistant
---

# Présentation de l'assistant IA

## Qu'est-ce que c'est ?

L'assistant est un **aide-documentaliste conversationnel** intégré à
l'application (page `/assistant`). Il répond en français à vos questions sur le
catalogue, les services de la médiathèque et votre propre situation, en citant
ses sources.

## Comment fonctionne-t-il ?

1. Votre question est recherchée dans un **index public** (catalogue : livres,
   auteurs, catégories) par une recherche **hybride** (similarité sémantique +
   mots-clés).
2. Votre **contexte personnel** (emprunts, réservations, amendes, statistiques)
   est ajouté à la volée — uniquement dans votre conversation, jamais indexé.
3. Un modèle de langage rédige une réponse avec des **citations** vérifiées
   ([S#] sources du catalogue, [P#] données personnelles, [A#] agrégats admin).

## Qui peut l'utiliser ?

Tout membre authentifié. Les administrateurs obtiennent en plus des réponses
appuyées sur des agrégats opérationnels (jamais de données nominatives d'autres
comptes).

## Limites assumées

- L'assistant peut se tromper : **les citations sont là pour vérifier**.
- Sans connexion aux fournisseurs d'IA, il répond « service indisponible » (503).
- Il ne peut **pas** exécuter d'actions sensibles (payer, annuler, supprimer,
  changer des droits) — voir « Limites de l'assistant ».
