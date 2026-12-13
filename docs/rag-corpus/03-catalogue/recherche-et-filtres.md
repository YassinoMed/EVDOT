---
titre: Recherche et filtres du catalogue
audience: membre
type: service
mots-cles: recherche, filtre, catalogue, pagination, tri, texte intégral
source-ui: /catalogue
---

# Recherche et filtres du catalogue

## Rechercher

La page `/catalogue` propose une recherche sur le **titre et le résumé**, propulsée
par un index plein-texte (FTS5) : la recherche tolère plusieurs mots, les termes
sont combinés et les résultats classés par pertinence. La recherche ne porte que
sur le contenu public du catalogue.

## Filtrer et trier

- Filtres par **catégorie** et par **disponibilité**.
- Tris proposés en liste blanche (par exemple titre, année) : un tri inconnu est
  refusé proprement (`parametre-invalide`) plutôt qu'ignoré.

## Pagination

Les listes sont **paginées côté serveur** (taille de page bornée, maximum 100
éléments) avec le nombre total de résultats. Les liens de pagination conservent
les filtres actifs.

## Fiche détaillée

Chaque résultat ouvre la fiche `/livres/{id}` : titre, auteur, catégorie, ISBN,
résumé, année, couverture, disponibilité, avis approuvés et note moyenne, avec les
actions d'emprunt, de réservation et d'ajout aux favoris.

## La recherche ne trouve rien ?

- Vérifiez l'orthographe et essayez moins de mots.
- Le catalogue n'indexe que les livres existants : un document absent du fonds ne
  peut pas être trouvé ; adressez une suggestion d'acquisition au personnel.
