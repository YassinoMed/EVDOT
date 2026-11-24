# Contrat API

## Conventions
- JSON `camelCase`, dates ISO 8601 UTC.
- Erreurs : `application/problem+json` (RFC 9457) avec `type`, `title`, `status`, `detail`, `traceId`, `errors` (validation).
- Création : `201 Created` + en-tête `Location`.
- Pagination : `?page=1&taille=20&tri=titre&sens=asc` → `PagedResult<T>{ items, page, taille, total }`.
- `operationId` stable = nom de l'endpoint (`WithName`).

## Table endpoints
| Méthode | Route | Politique | Succès | Erreurs |
|---|---|---|---|---|
| GET | /api/livres | anonyme | 200 | 400 |
| GET | /api/livres/{id} | anonyme | 200 | 404 |
| POST | /api/livres | PeutGererCatalogue | 201 | 400, 401, 403, 409 (ISBN) |
| PUT | /api/livres/{id} | PeutGererCatalogue | 204 | 400, 401, 403, 404, 409 |
| DELETE | /api/livres/{id} | PeutGererCatalogue | 204 | 401, 403, 404, 409 |
| CRUD | /api/auteurs, /api/categories | lecture anonyme / écriture PeutGererCatalogue | idem | 409 si lié à un livre |
| POST | /api/emprunts | PeutEmprunter | 201 | 400, 401, 404, 409 (indispo / limite 5) |
| GET | /api/emprunts/moi | PeutEmprunter | 200 | 401 |
| POST | /api/emprunts/{id}/retour | PeutGererCatalogue | 204 | 401, 403, 404, 409 (déjà rendu) |
| GET | /api/emprunts?enRetard=true | PeutGererCatalogue | 200 | 401, 403 |
| POST | /api/auth/inscription | anonyme (rate limit) | 201 | 400, 409, 429 |
| POST | /api/auth/connexion | anonyme (rate limit) | 200 | 400, 401, 423 (verrouillé), 429 |
| POST | /api/auth/refresh | anonyme (rate limit) | 200 | 401 |
| POST | /api/auth/deconnexion | authentifié | 204 | 401 |
| GET | /api/auth/moi | authentifié | 200 | 401 |
| GET/PUT | /api/admin/utilisateurs… | EstAdmin | 200/204 | 401, 403, 404 |

## Politiques
| Nom | Condition |
|---|---|
| PeutEmprunter | rôle ∈ {Membre, Bibliothecaire, Admin} |
| PeutGererCatalogue | rôle ∈ {Bibliothecaire, Admin} |
| EstAdmin | rôle = Admin |

## DTO principaux (`MediaLib.Shared`)
`LivreResume`, `LivreDetail`, `LivreCreer`, `LivreModifier`, `AuteurDto`, `CategorieDto`, `EmpruntDto`, `EmpruntCreer`, `InscriptionRequest`, `ConnexionRequest`, `TokenResponse`, `ProfilDto`, `PagedResult<T>`, `ProblemDetailsDto` (si besoin côté client).
Règle : DTO = `record` immuables, annotations de validation partagées (utilisées aussi par `EditForm`).

## Garde-fous
- Snapshot OpenAPI versionné dans `08-resultats/openapi.snapshot.json` ; tout diff doit être intentionnel.
