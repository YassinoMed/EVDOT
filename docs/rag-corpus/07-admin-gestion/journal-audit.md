---
titre: Journal d'audit
audience: personnel
type: service
mots-cles: audit, journal, traçabilité, qui, quand, IP
source-ui: /admin/audit
---

# Journal d'audit

## Ce qui est enregistré

Toute **mutation** passant par l'API (création, modification, suppression,
connexion, paiement, signalement…) est tracée automatiquement :

- action (méthode + chemin),
- entité concernée,
- auteur (identifiant utilisateur) si authentifié,
- statut de la réponse,
- adresse IP,
- horodatage.

## Ce qui n'est PAS enregistré

- Aucun **corps de requête** (ni mots de passe, ni contenu de messages, ni jetons).
- Aucune clé secrète : les secrets vivent hors de la base et du journal.

## Consulter

`/admin/audit` (politique « PeutGererCatalogue ») : filtres par période, auteur,
entité ; pagination côté serveur. La consultation elle-même est une lecture et
n'apparaît pas comme mutation.

## À quoi ça sert

- Répondre à « qui a changé quoi, quand » sans deviner.
- Éclaircir un incident (verrouillage, doublon, décision de modération).
- Documenter une annulation d'amende ou un changement de rôle.

## Bonnes pratiques

- Le journal est append-only : ne comptez pas sur une « correction » du passé,
  écrivez l'entrée corrective suivante.
- Une politique de rétention formalisée est prévue dans le programme de durcissement.
