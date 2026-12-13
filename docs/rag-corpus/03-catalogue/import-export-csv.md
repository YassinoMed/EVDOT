---
titre: Import et export CSV du catalogue
audience: personnel
type: service
mots-cles: CSV, import, export, masse, catalogue, fichier
source-ui: /gestion/import
---

# Import et export CSV du catalogue

## Export

`GET /api/livres/export.csv` (réservé au personnel) télécharge le catalogue au
format CSV : utile pour inventaire externe, étiquetage ou rétro-lecture dans un
tableur.

## Import

La page `/gestion/import` téléverse un **CSV de livres** :

1. Préparez le fichier avec les colonnes attendues (titre, ISBN, auteur, catégorie…).
2. Téléversez : chaque ligne est validée (ISBN obligatoire et valide, auteur et
   catégorie existants, unicité).
3. Le résultat d'import est **détaillé** (`ImportResultatDto`) : lignes créées,
   lignes rejetées avec motif.

## Erreurs courantes

- `format-csv-invalide` : séparateur ou colonnes non conformes.
- `isbn-duplique` : la ligne duplique un livre existant.
- Auteur ou catégorie introuvable : créez-les avant l'import.

## Bonnes pratiques

- Testez d'abord avec un petit fichier (5–10 lignes).
- Une ligne en échec n'empêche pas les suivantes : corrigez et réimportez.
- L'import est une opération réservée au personnel (politique
  « PeutGererCatalogue ») et tracée dans le journal d'audit.
