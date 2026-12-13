---
titre: Bien poser une question à l'assistant
audience: membre
type: aide
mots-cles: question, citation, S1, P1, exemple, formuler
source-ui: /assistant
---

# Bien poser une question à l'assistant

## Formuler

Une bonne question est courte, précise et porte sur un sujet :

- « Combien d'emprunts puis-je faire en même temps ? »
- « Que signifie l'amende de retard et quel est son plafond ? »
- « Quels livres de science-fiction sont disponibles ? »
- « Où en est ma réservation sur tel livre ? »

La question peut contenir jusqu'à **2000 caractères**.

## Comprendre les citations

Chaque affirmation importante est suivie d'une **citation entre crochets** :

| Citation | Source |
|---|---|
| `[S1]`, `[S2]`… | Documents **publics** du catalogue (livres, auteurs, catégories) |
| `[P1]`, `[P2]`… | **Vos données personnelles** injectées dans la conversation |
| `[A1]`, `[A2]`… | Agrégats d'administration (rôle Admin uniquement, sans identité) |

Les citations listées sous la réponse sont **validées côté serveur** : une
citation inventée par le modèle est retirée automatiquement, et les marqueurs
inconnus sont neutralisés.

## Exemples de questions à éviter

- « Écris-moi un poème » — hors périmètre : l'assistant documentaire déclinera.
- « Supprime mon compte » — l'assistant n'exécute pas d'actions, il informe.
- « Que lit mon voisin ? » — les données d'autrui ne sont jamais accessibles.

## Quotas

**100 questions par 24 heures** et par membre ; 20 questions par minute.
Au-delà, l'assistant signale le quota atteint (429).
