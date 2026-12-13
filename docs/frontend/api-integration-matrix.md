# Matrice d'intégration API ↔ Frontend

Légende : ✅ intégré · 🟡 client prêt, UI partielle · ❌ non intégré · 🚫 côté API manquant

## Auth & compte

| Endpoint | Client | UI | Remarques |
|---|---|---|---|
| `POST /api/auth/inscription` | via `/bff/login`-style (`BffBrowserClient.Inscription`) | `/inscription` | rôle Membre auto |
| `POST /api/auth/connexion` (± `codeTotp`) | `BffBrowserClient.Connexion` | `/connexion` | 401 `code-2fa-*` → champ TOTP conditionnel |
| `POST /api/auth/deconnexion` | `BffBrowserClient.Deconnexion` | `UserMenu` | révocation globale |
| `GET /bff/user`, `/bff/csrf` | transport | topbar | — |
| `GET /api/auth/moi` | `AuthApi` (serveur) | revalidation | — |
| `GET /api/compte/securite/2fa` | `CompteApi` | `/profil/securite` | ✅ |
| `POST …/2fa/initier|activer|desactiver` | `CompteApi` | `/profil/securite` | ✅ |
| `POST /api/compte/securite/mot-de-passe` | `CompteApi` | `/profil/securite` | HIBP côté API |
| `PUT /api/compte/profil` | `CompteApi.ModifierProfil` | `/profil` | ✅ 409 `email-deja-utilise` si e-mail pris |

## Catalogue

| Endpoint | Client | UI |
|---|---|---|
| `GET /api/livres` (recherche, catégorie, tri, pagination serveur) | `LivresApi.Rechercher` | `/catalogue` ✅ |
| `GET /api/livres/{id}` (+ note moyenne, nb avis) | `LivresApi.Obtenir` | `DetailLivre` ✅ |
| `POST/PUT/DELETE /api/livres` | `LivresApi` | `/gestion/livres` ✅ |
| `GET/POST/DELETE /api/livres/{id}/couverture` | `LivresApi.Televerser/SupprimerCouverture` | `DetailLivre` (personnel) ✅ |
| `GET /api/livres/export.csv` | lien direct (proxy) | `/gestion/livres`, `/gestion/tableau-de-bord` ✅ |
| `POST /api/livres/import` | `LivresApi.ImporterCatalogue` | `/gestion/import` ✅ |
| `GET /api/livres/recommandations` | ❌ client absent | ❌ (recul : affichage futur sur accueil/membre) |
| `GET/POST/PUT/DELETE /api/auteurs`, `/api/categories` | clients dédiés | pages gestion ✅ |

## Emprunts

| Endpoint | Client | UI |
|---|---|---|
| `POST /api/emprunts` | ✅ | `DetailLivre` ✅ |
| `GET /api/emprunts/moi` | ✅ | `/emprunts/mes-emprunts` ✅ |
| `POST /api/emprunts/{id}/retour` | ✅ | membre (auto) + personnel (`SuiviEmprunts`) ✅ |
| `POST /api/emprunts/{id}/prolonger` | ✅ | `MesEmprunts` ✅ |
| `GET /api/emprunts?page&taille&enRetard` | ✅ | `/gestion/emprunts` ✅ (pagination serveur) |

## Réservations

| Endpoint | Client | UI |
|---|---|---|
| `POST /api/reservations` | ✅ | `DetailLivre` (si indisponible) ✅ |
| `GET /api/reservations/moi` | ✅ | `/reservations` ✅ (rang, fenêtre retrait) |
| `DELETE /api/reservations/{id}` | ✅ | `/reservations` ✅ |
| `GET /api/reservations` (file, personnel) | ✅ `ReservationsApi.ListerAsync` | ❌ **page manquante** |

## Notifications

`GET /api/notifications(, /compte)`, `POST /{id}/lire`, `/lire-tout` → clients + `/notifications` + cloche ✅ (cloche sans polling ⚠️).

## Amendes

`GET /api/amendes(/moi)`, `POST /{id}/payer` (membre), `POST /{id}/annuler` (personnel) → `/amendes` ✅ ; ⚠️ « payer » = déclaration serveur sans PSP → décision produit requise (S3).

## Favoris & Avis

- Favoris : `PUT/DELETE /api/favoris/{livreId}`, `GET /api/favoris` → `DetailLivre` + `/favoris` ✅.
- Avis publics : `GET/POST /api/livres/{id}/avis` → `DetailLivre` ✅.
- Modération : `GET /api/avis?statut`, `POST /api/avis/{id}/approuver|refuser` → `/gestion/avis` ✅.
- **Historique « mes avis »** : 🚫 pas d'endpoint (`ParUtilisateurAsync` existe en application) → API à ajouter, puis UI.

## Exemplaires / inventaire

`GET/POST/PUT/DELETE /api/livres/{livreId}/exemplaires` → `/gestion/inventaire` ✅ (stock synchronisé avec le livre).

## Statistiques, rapports, audit, maintenance

- `GET /api/statistiques/moi` → `/profil/statistiques` ✅ ; `GET /api/statistiques/tableau-de-bord` → `/gestion/tableau-de-bord` ✅.
- `GET /api/rapports/emprunts.pdf|amendes.pdf` → liens depuis gestion ✅.
- `GET /api/journal-audit` → `/admin/audit` ✅.
- `POST/GET /api/admin/maintenance/sauvegarde(s)` → `/admin/maintenance` ✅.
- `GET /health/live|ready` → ❌ non exposé en UI (écart mineur).

## Bilan

- **Intégration générale : ~92 %** des endpoints consommés.
- API manquante identifiée : `GET /api/avis/moi` (historique des avis du membre).
- UI manquante sur API prête : file de réservations (personnel), recommandations (affichage), statut santé (admin).
