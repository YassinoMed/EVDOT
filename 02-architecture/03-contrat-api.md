# Contrat API

## Conventions

- JSON `camelCase`, UTF-8, dates `DateTimeOffset` en ISO-8601 UTC.
- Erreurs : `application/problem+json` (RFC 9457) avec `type`, `title`, `status`, `detail`, `instance`, `traceId` et l'extension stable `code`.
- Validation : `400` avec `errors` par champ ; aucune normalisation silencieuse des paramètres.
- Création : `201 Created` + en-tête `Location` relatif + ressource dans le corps.
- Pagination : `?page=1&taille=20&tri=...&sens=asc` → `PagedResult<T> { items, page, taille, total }`.
- Pagination base 1, taille de 1 à 100, page supérieure ou égale à 1, tri en liste blanche et tie-breaker stable par `id`.
- `operationId` stable = nom de l'endpoint (`WithName`).
- Codes HTTP autorisés : `200`, `201`, `204`, `400`, `401`, `403`, `404`, `409`, `429`.

## Table endpoints

| Méthode | Route | Politique | Succès | Erreurs |
|---|---|---|---|---|
| GET | `/api/livres` | anonyme | 200 | 400 |
| GET | `/api/livres/{id}` | anonyme | 200 | 404 |
| POST | `/api/livres` | PeutGererCatalogue | 201 | 400, 401, 403, 404, 409 |
| PUT | `/api/livres/{id}` | PeutGererCatalogue | 204 | 400, 401, 403, 404, 409 |
| DELETE | `/api/livres/{id}` | PeutGererCatalogue | 204 | 401, 403, 404, 409 |
| GET | `/api/auteurs` | anonyme | 200 | 400 |
| GET | `/api/auteurs/{id}` | anonyme | 200 | 404 |
| POST/PUT/DELETE | `/api/auteurs…` | PeutGererCatalogue | 201/204 | 400, 401, 403, 404, 409 |
| GET | `/api/categories` | anonyme | 200 | 400 |
| GET | `/api/categories/{id}` | anonyme | 200 | 404 |
| POST/PUT/DELETE | `/api/categories…` | PeutGererCatalogue | 201/204 | 400, 401, 403, 404, 409 |
| POST | `/api/emprunts` | PeutEmprunter | 201 | 400, 401, 404, 409 |
| GET | `/api/emprunts/moi` | PeutEmprunter | 200 | 400, 401 |
| GET | `/api/emprunts` | PeutGererCatalogue | 200 | 400, 401, 403 |
| POST | `/api/emprunts/{id}/retour` | propriétaire ou PeutGererCatalogue | 204 | 401, 404, 409 |
| POST | `/api/auth/inscription` | anonyme (rate limit) | 201 | 400, 409, 429 |
| POST | `/api/auth/connexion` | anonyme (rate limit) | 200 | 400, 401, 429 |
| POST | `/api/auth/refresh` | anonyme (rate limit) | 200 | 401, 429 |
| POST | `/api/auth/deconnexion` | authentifié | 204 | 401 |
| GET | `/api/auth/moi` | authentifié | 200 | 401, 404 |
| GET | `/api/admin/utilisateurs` | EstAdmin | 200 | 400, 401, 403 |
| PUT | `/api/admin/utilisateurs/{id}/role` | EstAdmin | 204 | 400, 401, 403, 404, 409 |
| POST | `/api/admin/utilisateurs/{id}/desactiver` | EstAdmin | 204 | 401, 403, 404 |
| POST | `/api/admin/utilisateurs/{id}/reactiver` | EstAdmin | 204 | 401, 403, 404 |

Un membre peut retourner son propre emprunt. Un emprunt appartenant à un autre membre est traité comme inexistant (`404`) afin de ne pas révéler son existence. Le personnel du catalogue peut retourner n'importe quel emprunt.

## Politiques

| Nom | Condition |
|---|---|
| PeutEmprunter | rôle ∈ {Membre, Bibliothecaire, Admin} |
| PeutGererCatalogue | rôle ∈ {Bibliothecaire, Admin} |
| EstAdmin | rôle = Admin |

La politique de repli de l'API exige un utilisateur authentifié. `AllowAnonymous` est explicite sur chaque route publique.

## DTO principaux (`MediaLib.Shared`)

- `LivreResume`, `LivreDetail`, `LivreCreer`, `LivreModifier`
- `AuteurDto`, `AuteurCreer`, `CategorieDto`, `CategorieCreer`
- `EmpruntDto` (sans identité du membre), `EmpruntAdminDto` (avec identité du membre)
- `InscriptionRequest`, `ConnexionRequest`, `RefreshTokenRequest`, `TokenResponse`
- `ProfilDto`, `UtilisateurAdminDto`, `ChangerRoleRequest`
- `PagedResult<T>`

`LivreCreer` et `LivreModifier` ont la même forme complète : `PUT` est un remplacement complet. `CategorieDto` expose `libelle` partout. Les DTO sont des `record` immuables avec annotations de validation partagées par l'API et `EditForm`.

## Codes métier

| HTTP | `code` principal |
|---:|---|
| 400 | `validation`, `parametre-invalide` |
| 401 | `non-authentifie`, `identifiants-invalides`, `jeton-invalide` |
| 403 | `acces-interdit` |
| 404 | `*-introuvable` |
| 409 | `isbn-duplique`, `element-lie`, `livre-lie`, `indisponible`, `limite-emprunts`, `deja-rendu`, `conflit-concurrence`, `email-deja-utilise` |
| 429 | `limite-de-taux` |

Un compte verrouillé, désactivé ou des identifiants erronés produit le même `401 identifiants-invalides` : aucun `423` n'est exposé.

## Garde-fous

- Snapshot OpenAPI versionné dans `08-resultats/openapi.snapshot.json` ; tout diff doit être intentionnel.
- L'API est la source de vérité des droits ; les `AuthorizeView` Blazor ne sont qu'une aide d'interface.
- Le BFF ne renvoie jamais `TokenResponse` au navigateur et conserve les jetons côté serveur.
- Les requêtes mutantes du BFF exigent un jeton anti-CSRF.
