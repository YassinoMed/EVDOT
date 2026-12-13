---
titre: Couvertures de livres
audience: personnel
type: service
mots-cles: couverture, image, téléversement, JPEG, PNG, WebP, 2 Mo
source-ui: /gestion/livres
---

# Couvertures de livres

## Ajouter une couverture

Depuis la gestion d'un livre, téléversez l'image de couverture :

- **Formats acceptés** : JPEG, PNG, WebP — le type déclaré **et** la signature
  réelle du fichier (magic bytes) sont vérifiés ; un fichier déguisé est refusé.
- **Taille maximale : 2 Mo**.
- Le fichier est renommé côté serveur (`livre-{id}.{ext}`) : le nom fourni n'est
  jamais utilisé, ce qui élimine les risques de traversée de chemin.

## Affichage publique

La couverture est servie publiquement avec le bon type MIME (`image/jpeg`,
`image/png`, `image/webp`) depuis la fiche du livre et les listes du catalogue.
Sans couverture, un emplacement réservé est affiché.

## Remplacer et supprimer

- Téléverser une nouvelle image **remplace** l'ancienne (même nommage par livre).
- La suppression retire la couverture du livre ; elle disparaît du catalogue.

## Recommandations

- Ratio de couverture de livre (portrait), largeur raisonnable (600–1200 px) :
  l'objectif est la lisibilité dans les listes.
- Respectez le droit d'auteur : utilisez les visuels fournis par les éditeurs ou
  les données de catalogue autorisées.
