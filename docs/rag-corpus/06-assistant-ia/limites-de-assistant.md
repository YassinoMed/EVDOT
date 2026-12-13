---
titre: Limites de l'assistant IA
audience: membre
type: regle
mots-cles: limites, interdits, actions, erreurs, 503, indisponible
source-ui: /assistant
---

# Limites de l'assistant IA

## L'assistant ne peut pas

- **Exécuter des actions sensibles** : payer une amende, annuler une amende,
  supprimer un compte, changer un rôle, valider un budget. Toute opération
  sensible exige une action humaine autorisée dans l'interface, jamais une
  réponse de l'IA.
- **Accéder aux données d'autres membres** : la cloison est technique et testée.
- **Modifier le catalogue** : il informe, il n'écrit pas.
- **Garantir l'exactitude absolue** : vérifiez les citations ; en cas de doute,
  la règle écrite fait foi.

## En cas d'indisponibilité

Si aucun fournisseur d'IA n'est joignable, l'assistant répond par une erreur
**503 « assistant-indisponible »** : ce n'est pas une panne de votre compte ni
des données. Réessayez plus tard. (Les clés de fournisseur sont gérées côté
serveur ; sans elles, l'assistant reste volontairement hors service.)

## Erreurs possibles

| Code | Signification |
|---|---|
| `assistant-quota-journalier` | 100 questions / 24 h atteintes |
| `assistant-indisponible` | Fournisseurs injoignables (503) |
| 429 | Trop de questions par minute (20/min) |

## Rappel

La réponse de l'assistant est un **contenu informatif**, borné en longueur, en
français, avec citations vérifiées. Ce n'est ni un acte administratif, ni un
avis juridique, ni une décision de la médiathèque.
