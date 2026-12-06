# Modèle de domaine

```mermaid
erDiagram
  AUTEUR ||--o{ LIVRE : ecrit
  CATEGORIE ||--o{ LIVRE : classe
  LIVRE ||--o{ EMPRUNT : concerne
  UTILISATEUR ||--o{ EMPRUNT : effectue
  UTILISATEUR ||--o{ REFRESH_TOKEN : possede
  LIVRE { int Id string Titre string Isbn string Resume int AnneePublication int NombreExemplaires int NombreDisponibles string CouvertureUrl int AuteurId int CategorieId byte RowVersion }
  AUTEUR { int Id string Nom string Prenom string Biographie }
  CATEGORIE { int Id string Libelle }
  EMPRUNT { int Id int LivreId string UtilisateurId datetime DateEmprunt datetime DateRetourPrevue datetime DateRetourEffective }
  UTILISATEUR { string Id string Nom string Prenom datetime DateInscription bool Actif }
  REFRESH_TOKEN { guid Id string UtilisateurId string TokenHash datetime Expire datetime Revoque guid Famille }
```

## Invariants (portés par le domaine, un test chacun)
| Réf | Règle | Où |
|---|---|---|
| R1 | ≤ 5 emprunts en cours par utilisateur | `EmpruntService` (comptage transactionnel) |
| R2 | Emprunt interdit si `NombreDisponibles == 0` | `Livre.Emprunter()` |
| R3 | `DateRetourPrevue = DateEmprunt + 21 jours` | `Emprunt.Creer()` |
| R4 | ISBN unique, 10 ou 13 caractères valides | index unique + `Isbn` value object |
| R5 | Auteur/catégorie non supprimable si livres liés → 409 | FK `Restrict` + vérification explicite |
| R6 | `0 ≤ NombreDisponibles ≤ NombreExemplaires` | contrainte `CHECK` + invariant |
| R7 | Un retour n'est enregistrable qu'une fois (409 sinon) | `Emprunt.Retourner()` |
| R8 | « En retard » = non rendu et `DateRetourPrevue < now` | spécification de requête |

## Concurrence
`Livre.RowVersion` (jeton de concurrence) + transaction d'emprunt. En cas de `DbUpdateConcurrencyException` : relecture limitée (1 retry) puis 409. Test : N emprunts parallèles sur un livre à 1 exemplaire → exactement 1 succès.

## Remarques de modélisation
- ISBN : valider le format (10/13) ; la validation du chiffre de contrôle est un bonus non bloquant.
- Suppression de livre avec emprunts historiques : refuser (409), décision ADR 0009.
- Désactivation d'utilisateur : `LockoutEnd` pour le lockout temporaire et `Actif` pour la désactivation administrative, décision ADR 0010.
