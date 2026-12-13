# Assistant QA — Phase 0 : audit

- **Date** : 2026-12-13
- **Branche** : `main` · **HEAD** : `09a9eba`
- **Périmètre** : assistant RAG existant (frontend Blazor, client API, DTO, endpoints, persistance, tests, design system).
- **Méthode** : lecture seule. Aucun fichier source, contrat, migration ou configuration n'a été modifié pendant cet audit. Seuls les documents `docs/assistant-qa/*` sont créés.
- **Règle de travail** : aucune opération destructive, aucun commit, aucun push, aucune migration exécutée.

---

## 1. État Git et préservation du travail existant

| Élément | Constat |
|---|---|
| Branche / HEAD | `main` / `09a9eba` |
| Travail local | Nombreux fichiers modifiés et non suivis (assistant RAG, motion GSAP/Lenis, BFF, tests CRUD, docs). **Aucun n'a été supprimé, réinitialisé ou écrasé.** |
| Fonctionnalité assistant | Présente dans l'arbre de travail, non commitée : ADR 0014, entités, services, endpoints, pages, migration, tests. |
| Répertoire `docs/assistant-qa` | Absent avant cet audit ; créé pour les livrables de la mission. |

> Conséquence : toute intervention ultérieure doit rester additive et préserver les modifications existantes, y compris les pages `Assistant.razor` / `AssistantAdmin.razor` qui seront modernisées sans perte fonctionnelle.

---

## 2. Baseline d'exécution (preuve)

Commandes exécutées avec le SDK 10.0.404 (`DOTNET_ROOT=$HOME/.dotnet`) :

```bash
dotnet build MediaLib.slnx --no-restore -warnaserror
dotnet test MediaLib.slnx --no-build
```

| Projet de test | Résultat | Total |
|---|---:|---:|
| `MediaLib.Domain.Tests` | 18 réussis | 18 |
| `MediaLib.Application.Tests` | 145 réussis | 145 |
| `MediaLib.ArchTests` | 11 réussis | 11 |
| `MediaLib.Api.IntegrationTests` | 14 réussis | 14 |
| `MediaLib.Web.Tests` | **12 réussis, 3 échecs** | 15 |
| `MediaLib.E2E` | 3 ignorés (normal sans `E2E_BASE_URL`) | 3 |

- Build : **0 avertissement, 0 erreur**.
- **Défaut de baseline à corriger avant la validation finale** : 3 tests bUnit préexistants échouent dans `tests/MediaLib.Web.Tests/PrimitivesTests.cs` :
  - `ClocheNotificationsExposeLeNombreDeNonLues` → `MissingBunitAuthorizationException` (`IAuthorizationService` non fourni).
  - `MenuUtilisateurAuthentifieAfficheIdentiteEtDeconnexion` → même cause.
  - `MenuUtilisateurAnonymeProposeConnexionEtInscription` → `IBffBrowserClient` non enregistré dans le conteneur bUnit.
- Cause : configuration de test incomplète (`AddAuthorizationCore()` au lieu de `AddAuthorization()`, fake `IBffBrowserClient` manquant), pas une régression produit démontrée. La correction est un prérequis de la Phase 7/8 (test-only, sans désactivation de test — règle AGENTS 9).

---

## 3. Cartographie du frontend

### 3.1 Structure

- Hôte : `src/MediaLib.Web` (Blazor Web App Auto, SSR + InteractiveServer, BFF).
- Client : `src/MediaLib.Web.Client` (WASM + composants partagés).
- 25 routes `@page` relevées ; l'assistant en occupe deux : `/assistant` et `/admin/assistant`.
- `wwwroot/css/app.css` : **3 379 lignes**, deux couches de tokens (base puis « Enterprise visual refresh »), thème clair/sombre par `data-theme`.
- Motion : GSAP 3.13 + ScrollTrigger + Lenis 1.3.15 vendored, `js/motion.js`, amélioration progressive (ADR 0013).
- Aucune bibliothèque UI tierce, aucun package Markdown, aucun sanitizer HTML.

### 3.2 Routes et rôles

| Zone | Route | Garde | Rendu |
|---|---|---|---|
| Membre authentifié | `/assistant` | `[Authorize]` (tout utilisateur connecté) | `InteractiveAuto` |
| Admin | `/admin/assistant` | `[Authorize(Policy = Politiques.EstAdmin)]` | `InteractiveAuto` |
| Admin QA demandé | `/admin/assistant/qa` | **absente** | — |

- `NavMenu.razor` expose « Assistant » dans « Mon espace » et « Assistant » dans « Administration ».
- `App.razor` : `AuthorizeRouteView` + `RedirectToLogin` (retour `/connexion?returnUrl=…`) + panneau « Accès refusé » si authentifié sans rôle.
- La sécurité ne repose pas sur le menu : les endpoints admin portent `.RequireAuthorization(Politiques.EstAdmin)`.

---

## 4. Audit de `/assistant` (membre)

Fichier : `src/MediaLib.Web.Client/Pages/Assistant.razor` (275 lignes).

### 4.1 Matrice fonctionnelle

| Exigence mission | État | Preuve / limite |
|---|---|---|
| Interface de conversation | **Partiel** | Fil de messages + formulaire, mais mise en page minimale (un `<select>`, pas de sidebar). |
| Zone de saisie + bouton d'envoi | **Oui** | `<textarea>` + `<button type="submit">`. |
| Envoi avec `Enter`, nouvelle ligne avec `Shift+Enter` | **Non** | Aucun `@onkeydown` ; dans un `<textarea>` d'un `<form>`, `Enter` insère une nouvelle ligne et ne soumet pas. |
| Limite 2 000 caractères | **Partiel** | `maxlength="2000"` + DTO `StringLength(2000, MinimumLength=2)` ; **aucun compteur** ni message de dépassement. |
| Indicateur de génération | **Partiel** | Spinner `page-loading` global ; pas de skeleton de bulle ni d'état `aria-busy` sur le fil. |
| Prévention des doubles soumissions | **Oui (partiel)** | `_envoi` + `_envoiOuVide` + bouton désactivé ; pas de garde explicite dans la méthode hors ce test, ni de verrou de formulaire. |
| Affichage des réponses | **Partiel** | Texte brut dans `<p class="assistant-message__body">` (`white-space: pre-wrap`). Markdown non rendu, HTML non interprété (bon point sécurité). |
| Historique des conversations | **Partiel** | `<select>` alimenté par `MesConversationsAsync` (page 1, taille 20 par défaut) ; pas de dates, compteurs, recherche ni pagination. |
| Création d'une nouvelle conversation | **Oui** | `NouvelleConversation()` remet `_conversationId` à `null` ; la conversation est créée côté serveur au premier message. |
| Suppression avec confirmation | **Non** | Bouton direct `SupprimerConversationAsync`, aucun dialogue. |
| Conservation du contexte | **Oui** | `ConversationId` transmis à chaque question ; historique serveur borné à 6 messages dans le prompt. |
| Gestion des erreurs et reprise | **Partiel** | Seuls `assistant-indisponible`, `assistant-quota-journalier`, `assistant-limite-conversations` sont mappés. La question est vidée **avant** l'appel : perdue en cas d'échec. |
| Citations `[S#]`, `[P#]`, `[A#]` | **Partiel** | Affichage du `SourceId` + titre, sans type, extrait, URL ni lien ; `AssistantReponse.Sources` est ignoré. |
| Sources cliquables | **Non** | Aucun `<a>` ; `citation.Url` n'est jamais utilisé. |
| Informations fournisseur | **Non** | `AssistantReponse.Fournisseur` est disponible mais jamais affiché. |
| Date de réponse | **Oui** | `CreeLe` affiché en `LocalDateTime.ToString("g")` + `datetime` ISO. |
| Feedback | **Partiel** | Seul le signalement existe (motif 5–500) ; aucun accusé de succès, pas de vote utile/inutile (backend absent). |
| Signalement | **Partiel** | Formulaire inline fonctionnel ; validation silencieuse (bouton inactif sans message), pas d'état « envoyé ». |
| Questions suggérées | **Partiel** | Deux exemples textuels dans l'état vide, non interactifs, non catégorisés, non conditionnés à l'auth. |

### 4.2 Problèmes UX et techniques constatés

1. **Perte de la question en cas d'erreur** : `_question = string.Empty` avant l'appel ; la réponse d'erreur ne restaure rien.
2. **Message utilisateur affiché seulement après succès** : en cas d'échec, l'utilisateur ne voit pas sa question dans le fil.
3. **Identifiant synthétique `Guid.Empty`** pour le message utilisateur : incompatible avec des clés de rendu stables (`@key`) et source de doublons si plusieurs messages.
4. **Aucune annulation** : tous les appels utilisent `CancellationToken.None` ; navigation pendant une génération non interrompue.
5. **Course de chargement** : changement rapide de conversation → une réponse lente peut écraser l'état de la conversation sélectionnée.
6. **`aria-live` sur tout le fil** : risque de réannoncer l'ensemble des messages à chaque rendu ; pas de `role="log"` ni de `aria-busy`.
7. **Pas d'auto-scroll** vers le dernier message ; pas de focus géré après envoi.
8. **Bouton `.btn-ghost`** utilisé sur fond clair alors que le style moderne le définit avec un texte blanc translucide (contraste insuffisant, cf. §8).
9. **Style `.assistant-message`** limité à 46 rem, sans distinction visuelle forte user/assistant, sans cartes de citations.
10. **Pas de lien profond** vers une conversation (`?conversation=…`) ; l'état est perdu au rechargement.

---

## 5. Audit de `/admin/assistant` (admin)

Fichier : `src/MediaLib.Web.Client/Pages/Admin/AssistantAdmin.razor` (181 lignes).

| Fonction | État | Limite |
|---|---|---|
| Indicateurs agrégés | **Oui** | 6 cartes : conversations, messages, messages 24 h, utilisateurs actifs 24 h, signalements ouverts, fragments indexés. |
| État de l'index | **Oui** | Statut + date de dernière indexation. |
| Usage fournisseurs | **Partiel** | Nombre de messages par fournisseur ; `JetonsEntree` / `JetonsSortie` du DTO ne sont pas affichés. |
| Signalements | **Partiel** | Tableau limité à 50, sans filtre de statut, sans pagination, sans commentaire de décision (l'API l'accepte). |
| Traitement | **Oui** | « Marquer traité » / « Rejeter » ; pas de confirmation ni de saisie de commentaire. |
| Réindexation | **Oui** | Bouton + message de résultat ; erreur générique ; pas de confirmation. |
| Confidentialité | **Respectée** | Aucun contenu de conversation, aucun `UtilisateurId` affiché ; le DTO de signalement contient pourtant ces identifiants. |
| QA / tests de questions | **Absent** | Aucune route `/admin/assistant/qa`, aucun outil d'évaluation. |
| Style | **Défaillant** | Les deux `<section class="panel">` n'ont **aucune règle CSS `.panel`** dans `app.css` ; elles s'affichent sans surface ni bordure. |

---

## 6. Audit du client API et des DTO

### 6.1 `IAssistantApi`

Fichier : `src/MediaLib.Web.Client/Api/IAssistantApi.cs` (112 lignes), implémentation `AssistantApi` basée sur `BffApiClient`.

| Méthode | Verbe / chemin | Utilisée par l'UI |
|---|---|---|
| `PoserQuestionAsync` | `POST /api/assistant/messages` | Oui |
| `MesConversationsAsync` | `GET /api/assistant/conversations?page&taille` | Oui |
| `ObtenirConversationAsync` | `GET /api/assistant/conversations/{id}` | Oui |
| `SupprimerConversationAsync` | `DELETE /api/assistant/conversations/{id}` | Oui |
| `SignalerAsync` | `POST /api/assistant/messages/{id}/signaler` | Oui |
| `StatistiquesAdminAsync` | `GET /api/admin/assistant/statistiques` | Oui |
| `SignalementsAsync` | `GET /api/admin/assistant/signalements?page&taille&statut` | Oui |
| `TraiterSignalementAsync` | `POST /api/admin/assistant/signalements/{id}/traiter` | Oui |
| `ReindexerAsync` | `POST /api/admin/assistant/reindex` | Oui |

- Tous les appels passent par `IBffTransport` → cookie HttpOnly + jeton anti-CSRF sur les mutations.
- `BffApiClient.EnsureSuccessAsync` convertit toute réponse non 2xx en `ApiException` normalisée (`StatusCode`, `Title`, `Detail`, `Errors`, `Code`).

### 6.2 DTO (`src/MediaLib.Shared/Dto/AssistantDto.cs`, 122 lignes)

| DTO | Champs | Constat |
|---|---|---|
| `AssistantQuestion` | `Message` (2–2000), `ConversationId?` | Validation DataAnnotations. |
| `AssistantReponse` | `ConversationId`, `MessageId`, `Reponse`, `Fournisseur`, `Sources`, `Citations`, `CreeLe` | **Pas de modèle, latence, jetons** ; `Fournisseur` non affiché. |
| `AssistantSourceDto` | `Id`, `Type`, `SourceId`, `Titre`, `Url`, `Extrait` | Toutes les sources récupérées, y compris non citées. |
| `AssistantCitationDto` | `SourceId`, `Type`, `Titre`, `Url`, `Extrait` | **Pas de score** (l'entité `AssistantCitation.Score` existe). |
| `AssistantConversationResume` | `Id`, `Titre`, `MisAJourLe`, `Messages` | Pas de dernier message ni d'aperçu. |
| `AssistantMessageDto` | `Id`, `Role`, `Contenu`, `CreeLe`, `Citations` | **Pas de fournisseur/modèle/latence/jetons**, alors que l'entité les persiste. |
| `AssistantConversationDetail` | `Id`, `Titre`, dates, `Messages` | — |
| `SignalementAssistantRequest` | `Motif` (5–500) | — |
| `TraiterSignalementRequest` | `Decision` (`traite`/`rejete`), `Commentaire?` | — |
| `AssistantSignalementDto` | Ids, `UtilisateurId`, motif, statut, dates, décideur, décision | Contient des identifiants ; l'UI admin ne les affiche pas. |
| `AssistantAdminStats` | 8 indicateurs + usage | `UsageParFournisseur` contient les jetons, non affichés. |
| `AssistantReindexResultatDto` | documents, chunks, durée, date | — |

**Écart clé** : les métadonnées de génération sont **persistées** dans `AssistantMessage` (`Fournisseur`, `Modele`, `JetonsEntree`, `JetonsSortie`, `LatenceMs`) mais **jamais exposées** par `AssistantMessageDto` ni `AssistantReponse` (hors fournisseur). L'UI ne peut donc pas les afficher après rechargement, et l'espace QA admin ne peut pas les inspecter sans évolution du contrat.

---

## 7. Audit du backend assistant

### 7.1 Endpoints

| Verbe / route | Auth | Rate limit | Succès | Erreurs documentées |
|---|---|---|---|---|
| `POST /api/assistant/messages` | Authentifié (FallbackPolicy JWT) | `assistant` 20/min | 200 | 400, 401, 404, 409, 429, 503 |
| `GET /api/assistant/conversations` | Authentifié | — | 200 | 400, 401 |
| `GET /api/assistant/conversations/{id}` | Authentifié | — | 200 | 401, 404 |
| `DELETE /api/assistant/conversations/{id}` | Authentifié | — | 204 | 401, 404 |
| `POST /api/assistant/messages/{id}/signaler` | Authentifié | `assistant` 20/min | 204 | 400, 401, 404 |
| `GET /api/admin/assistant/statistiques` | Admin | — | 200 | 401, 403 |
| `GET /api/admin/assistant/signalements` | Admin | — | 200 | 400, 401, 403 |
| `POST /api/admin/assistant/signalements/{id}/traiter` | Admin | — | 204 | 400, 401, 403, 404, 409 |
| `POST /api/admin/assistant/reindex` | Admin | `assistant-admin` 5/min | 200 | 401, 403, 503 |

- Groupe membre : pas de `.RequireAuthorization()` explicite, mais la `FallbackPolicy` JWT exige un utilisateur authentifié ; chaque handler vérifie en plus `principal.UtilisateurId()`.
- Groupe admin : `.RequireAuthorization(Politiques.EstAdmin)`.
- 409 possible sur `POST /messages` : limite de conversations (50) ou conversation inexistante (404) ; conflit de concurrence possible via gestionnaire global.
- 503 : `AssistantUnavailableException` / `AssistantProviderException` → `assistant-indisponible` (jamais de détail fournisseur).

### 7.2 Limites et options

| Option | Valeur | Effet UI |
|---|---:|---|
| `MaxQuestionLength` | 2 000 | compteur / validation |
| `MaxReponseLength` | 6 000 | troncature serveur |
| `MaxMessagesParJour` | 100 / 24 h | 429 `assistant-quota-journalier` |
| `MaxConversations` | 50 | 409 `assistant-limite-conversations` |
| `HistoriqueMessages` | 6 | contexte de conversation |
| `MaxContextChunks` | 6 | citations max probables |
| `MaxChunksEnMemoire` | 2 000 | plafond de recherche |
| `Temperature` | 0,2 | — |
| `MaxJetonsSortie` | 900 | — |
| Rate limit assistant | 20/min | 429 `limite-de-taux` |
| Rate limit admin reindex | 5/min | 429 `limite-de-taux` |

### 7.3 Gestion des erreurs (ProblemDetails)

`ErreurMetier.Problem` produit `application/problem+json` avec `type`, `title`, `status`, `detail`, `instance`, `code`, `traceId`.

| Code | HTTP | Sens |
|---|---:|---|
| `assistant-requete-invalide` | 400 | question vide/trop longue ou motif invalide |
| `assistant-conversation-introuvable` | 404 | conversation inexistante ou d'un autre utilisateur |
| `assistant-message-introuvable` | 404 | message inexistant ou d'un autre utilisateur |
| `assistant-signalement-introuvable` | 404 | signalement inconnu |
| `assistant-signalement-deja-traite` | 409 | double traitement |
| `assistant-limite-conversations` | 409 | 50 conversations atteintes |
| `assistant-quota-journalier` | 429 | 100 questions / 24 h |
| `assistant-indisponible` | 503 | les deux fournisseurs ont échoué / assistant coupé |
| `limite-de-taux` | 429 | rate limiter ASP.NET (20/min ou 5/min) |
| `non-authentifie` | 401 | jeton absent/invalide |
| `acces-interdit` | 403 | rôle insuffisant |
| `conflit-concurrence` | 409 | concurrence EF |
| `erreur-interne` | 500 | exception non gérée (détail masqué) |

- Les erreurs de validation DataAnnotations (400) arrivent dans `errors` (dictionnaire champ → messages) ; `ApiException` les capture.
- **L'UI actuelle n'exploite ni `Errors`, ni `Code` de façon exhaustive, ni le statut** : un seul `switch` sur trois codes, sinon `Detail` brut ou message génériques.
- Le BFF peut aussi produire `502` (« API indisponible ») et `504` (« API indisponible », timeout) : non traités par la page.

### 7.4 Persistance et confidentialité

- 6 entités : `AssistantConversation`, `AssistantMessage`, `AssistantCitation`, `AssistantIndexChunk`, `AssistantReport`, `AssistantIndexState`.
- Index public uniquement (livres, auteurs, catégories) ; aucune donnée personnelle indexée.
- Contexte personnel `[P1]` (emprunts, favoris, amendes, statistiques) et agrégats admin `[A1]` construits à la volée pour l'utilisateur authentifié.
- Conversations privées : `AppartientA` → **404** (pas 403) pour ne pas divulguer l'existence d'une conversation étrangère.
- Signalements : métadonnées uniquement ; l'admin ne voit jamais le contenu de la conversation.
- Audit sans contenu : `assistant-question`, `assistant-signalement`, `assistant-conversation-supprimee`, `assistant-signalement-traite`, `assistant-reindexation`.
- Aucune clé API côté client ; `Assistant:GeminiApiKey` / `Assistant:NvidiaApiKey` en configuration serveur (User Secrets / variables d'environnement).

**Point d'attention backend (hors périmètre UI)** : pour une première question, `AssistantService` crée et persiste la conversation **avant** l'appel au fournisseur. Si la génération échoue (503), une conversation vide reste en base et compte dans la limite de 50. Une nouvelle tentative sans `ConversationId` crée une seconde conversation. À documenter comme évolution backend (création après succès ou nettoyage sur échec), sans la corriger dans cette mission frontend.

---

## 8. Audit du design system

### 8.1 Tokens et thèmes

- Deux couches `:root` : tokens historiques (ligne 1) puis « Enterprise visual refresh » (ligne 2084) qui redéfinit couleurs, rayons, ombres, transitions, typographies.
- `:root[data-theme="dark"]` redéfinit les mêmes tokens ; bascule via `ThemeToggle` + `theme.js` + script anti-flash dans `App.razor`.
- Typographies : `--md-font-sans` (Avenir/Segoe UI…) et `--md-font-display` (Iowan/Palatino/Georgia).
- Couleurs principales : vert profond `#0b6b5a` (clair) / `#5eead4` (sombre), accent ambre, danger rouge.
- Rayons : `--md-radius-sm` 0.8rem, `--md-radius` 1.2rem, `--md-radius-lg` 1.9rem.
- Ombres et transitions cohérentes ; focus visible global `:focus-visible` 3px.

### 8.2 Composants disponibles

`ConfirmationModal` (dialog, focus, Escape, Tab piégé), `Pagination`, `Skeleton`, `ThemeToggle`, `NotificationBell`, `UserMenu`. **Aucun composant de chat, bulle, citation, saisie conversationnelle ou état d'erreur dédié.**

Classes réutilisables : `.page-header`, `.btn` (`btn-primary`, `btn-outline`, `btn-danger`, `btn-sm`, `btn-ghost`), `.alert` (`--success`, `--error`), `.state-panel`, `.stat-card`, `.table-wrap`, `.form-input`, `.modal-backdrop` / `.modal`, `.spinner`, `.sr-only`, `.muted`.

### 8.3 Défauts constatés

| # | Constat | Preuve | Impact |
|---|---|---|---|
| D1 | `.panel` utilisé mais non défini | `AssistantAdmin.razor` lignes 47 et 68 ; aucun `.panel` dans `app.css` | Sections admin sans surface ni bordure |
| D2 | `.btn-ghost` blanc sur fond clair | `app.css` ligne 2832 : `color: #eef4f1`, fond translucide blanc | Contraste insuffisant pour « Supprimer », « Signaler », « Annuler » dans `/assistant` |
| D3 | `.modal` bordure codée en dur `#cfc9be` | `app.css` ligne 1533 | Bordure claire peu lisible en thème sombre |
| D4 | Deux couches de tokens | lignes 1 et 2084 | Complexité de maintenance ; les composants anciens peuventhériter de valeurs inattendues |
| D5 | Style assistant minimal | `app.css` lignes 3246–3379 | Pas de hiérarchie visuelle « chat », pas de cartes de citations, pas de sidebar |
| D6 | `white-space: pre-wrap` sur le corps | ligne 3312 | Markdown affiché brut ; pas de rendu structuré |

### 8.4 Responsive et accessibilité actuels

- Breakpoints existants : 74rem, 56rem, 40rem, 720px.
- `/assistant` : `assistant-layout` en une colonne ; formulaire passe en une colonne sous 720px ; pas de drawer de conversations.
- Points positifs : `sr-only` sur le label de question, `aria-live="polite"` sur le fil, `role="status"` sur les chargements, focus visible global, boutons désactivés pendant l'envoi.
- Manques : compteur de caractères, `role="log"`, `aria-busy`, gestion du focus après envoi, confirmation de suppression, annonce du succès de signalement, navigation clavier complète dans la liste des conversations, contrastes `.btn-ghost`.
- Motion : Lenis capture le scroll global ; le fil de chat devra porter `data-lenis-prevent` et un `overscroll-behavior: contain` pour éviter les conflits. `prefers-reduced-motion` est déjà respecté par le thème et `motion.js`.

---

## 9. Audit des tests

### 9.1 Inventaire

| Niveau | Fichiers | Couverture assistant |
|---|---|---|
| Domaine | `tests/MediaLib.Domain.Tests` | Entités assistant non couvertes spécifiquement (couvertes indirectement). |
| Application | `tests/MediaLib.Application.Tests/Assistant/*` | **22 tests** : 7 prompts, 4 retriever, 11 service (création, rattachement, propriété, citations invalides, dégradation lexicale, panne, contexte P1/A1, validation, listing, suppression, signalement). |
| API intégration | `tests/MediaLib.Api.IntegrationTests/AssistantEndpointsTests.cs` | **6 tests** : 401, réponse + citations, isolation 404, 503 ProblemDetails, signalement + admin (403/200/204), réindexation (403/200). |
| Web bUnit | `tests/MediaLib.Web.Tests` | **Aucun test assistant** ; 3 échecs de baseline (§2). |
| E2E Playwright | `tests/MediaLib.E2E` | **Aucun parcours assistant** ; 3 tests publics ignorés sans `E2E_BASE_URL`. |
| Architecture | `tests/MediaLib.ArchTests` | 11 tests ; protège l'absence de référence `Api`/`Infrastructure` dans le client. |

### 9.2 Outillage disponible

- bUnit **2.15.2**, xUnit **2.9.3**, Shouldly **4.3.0**.
- Playwright **1.65.1** (tests gated par `E2E_BASE_URL`, navigateurs à installer).
- Aucun framework de test de composants supplémentaire nécessaire.
- `EmpruntsApiTests` fournit un modèle de `TransportCapture` pour tester les chemins d'URL des clients typés.

### 9.3 Lacunes de couverture à combler

- Rendu d'une conversation, bulles user/assistant, dates, fournisseur.
- Saisie : Entrée / Shift+Entrée, compteur, limite 2 000, prévention double soumission.
- Citations valides, inconnues, URL internes/externes, `javascript:`.
- Rendu Markdown sécurisé (HTML brut, `<script>`, balises de contexte falsifiées).
- Signalement (validation, succès, échec), suppression avec confirmation.
- Erreurs 400/401/403/404/409/429/503 + réseau + JSON invalide.
- Isolation des conversations côté UI (ne jamais afficher une conversation étrangère).
- Contrôle des rôles sur `/admin/assistant/qa`.
- Navigation clavier, responsive, thème sombre, contrastes.
- Régression sur les composants existants (après correction bUnit).

---

## 10. Revue de sécurité frontend

| Contrôle | État | Commentaire |
|---|---|---|
| Secrets dans le client | **Conforme** | Aucune clé API ; configuration serveur uniquement. |
| Authentification | **Conforme** | Cookie HttpOnly via BFF (ADR 0005), `AuthorizeRouteView`. |
| CSRF | **Conforme** | `BrowserBffTransport` ajoute `RequestVerificationToken` à toute mutation ; BFF valide. |
| Isolation des données | **Conforme côté backend** | Contexte construit pour l'utilisateur authentifié ; 404 sur conversation étrangère ; admin sans contenu. |
| XSS — rendu actuel | **Conforme** | Texte Razor échappé ; aucun `MarkupString`. |
| XSS — futur Markdown | **À concevoir** | Ne jamais utiliser `MarkupString` avec du contenu modèle ; parser structuré + rendu Razor. |
| Liens de citation | **À sécuriser** | `Url` serveur non validée côté client ; `/auteurs/…` et `/categories/…` n'existent pas ; bloquer `javascript:`, `data:`, `//`. |
| Injection de prompt | **Couverte backend** | Nonce par requête, délimiteurs, validation des citations, réponse bornée. L'UI ne doit pas afficher les prompts. |
| Données personnelles dans l'URL | **Conforme** | Aucune conversation dans l'URL ; identifiants GUID. |
| Stockage navigateur | **Conforme** | Aucune conversation en `localStorage` ; seul le thème est stocké. |
| Journaux console | **À vérifier** | Ne jamais logguer contenu, motif ou identifiants ; les erreurs API ne doivent pas être `ToString()` en production. |
| Admin QA | **À cadrer** | Utiliser uniquement les endpoints existants et les conversations de l'admin courant ; ne jamais appeler la liste des signalements ni exposer des identifiants. |
| 503 / détails internes | **Conforme** | Message générique ; ne pas afficher `Detail` brut des 5xx ni `traceId`. |

---

## 11. Registre des constats

Sévérité : **B** bloquant, **M** majeur, **m** modéré, **i** informatif.

| ID | Sévérité | Constat | Preuve | Phase cible |
|---|---|---|---|---|
| F-01 | **M** | `/assistant` incomplet vs expérience QA demandée (Entrée, compteur, confirmation, reprise, citations, fournisseur, suggestions). | §4 | 1–4 |
| F-02 | **M** | `/admin/assistant/qa` absent ; aucune instrumentation QA (scores, modèle, latence, jetons, fallback forcé, historique persistant). | §5, §7 | 5 + évolutions |
| F-03 | **M** | URLs de citations auteurs/catégories pointent vers des routes inexistantes (`/auteurs/{id}`, `/categories/{id}`) ; seuls `/livres/{id}` existent. | `AssistantIndexer.cs` lignes 73/87/98 ; routes §3.2 | 2 (whitelist UI) + évolution backend |
| F-04 | **M** | Métadonnées de génération persistées mais non exposées (`Modele`, jetons, latence) ; score de citation non exposé. | §6.2 | 2 (enrichissement additif) |
| F-05 | **m** | `.panel` non défini ; `.btn-ghost` à faible contraste sur fond clair ; bordure de modale codée en dur. | §8.3 | 6 |
| F-06 | **m** | 3 tests bUnit préexistants en échec (configuration d'autorisation/services). | §2 | 7 (test-only) |
| F-07 | **m** | Aucun test frontend assistant, aucun E2E assistant. | §9 | 7 |
| F-08 | **m** | Gestion d'erreurs UI trop générique ; `Errors`, `Code`, 400/401/403/404/502/504 non exploités. | §4.1, §7.3 | 4 |
| F-09 | **m** | Pas d'idempotence ; la question est perdue en cas d'échec ; une première génération en échec peut laisser une conversation vide. | §4.2, §7.4 | 1/4 + évolution backend |
| F-10 | **m** | Accessibilité du fil insuffisante (`aria-live` global, pas de `role=log`/`aria-busy`, focus, compteur, confirmation). | §8.4 | 6 |
| F-11 | **i** | Appels sans `CancellationToken` ; course de chargement de conversation. | §4.2 | 1 |
| F-12 | **i** | Liste de conversations limitée à un `<select>` (20 par défaut), sans dates/compteurs/pagination. | §4.1 | 1 |
| F-13 | **i** | Le prompt demande « sans markdown lourd » alors que l'UI devra rendre un sous-ensemble sûr ; aucune exécution HTML. | `AssistantPrompts.cs` ligne 31 | 2 |
| F-14 | **i** | Message de validation « entre 1 et 2000 » alors que le minimum est 2. | `ErreursMetier.cs` ligne 203 | 4 (message) |
| F-15 | **i** | Page admin : jetons non affichés, signalements sans filtre/pagination/commentaire. | §5 | 5/6 |
| F-16 | **i** | Le DTO de signalement expose `UtilisateurId`/`ConversationId`/`MessageId` ; l'UI ne les affiche pas (à préserver). | §6.2 | 5 |

---

## 12. Contraintes et décisions à valider

1. **Aucune nouvelle dépendance** : le rendu Markdown sera un sous-ensemble maison rendu en composants Razor (pas de `MarkupString`), ou l'affichage restera texte brut si le rendu n'est pas validé.
2. **Aucune nouvelle route backend** : l'espace QA admin utilisera `POST /api/assistant/messages` (et `DELETE` de ses propres conversations), avec les limites existantes. Les scores lexical/vectoriel, le modèle, la latence serveur, les jetons et le forçage du fallback seront documentés comme évolutions si le contrat n'est pas enrichi.
3. **Enrichissement additif optionnel des DTO** (recommandé) : ajouter `Modele`, `JetonsEntree`, `JetonsSortie`, `LatenceMs` à `AssistantReponse` et `AssistantMessageDto`, avec paramètres optionnels en fin de record. Aucun endpoint nouveau ; rétrocompatible JSON.
4. **Correction des 3 tests bUnit** : prérequis pour une validation finale verte ; modification limitée aux tests (enregistrement `AddAuthorization()` + fake `IBffBrowserClient`).
5. **ADR 0016** à créer au démarrage de la Phase 1 : portée QA, rendu Markdown sûr, enrichissement additif, absence de nouvelle dépendance/route.
6. **Préservation** : les pages existantes seront modernisées sans suppression de fonctionnalité ; les contrats API ne seront modifiés qu'après validation explicite.

---

## 13. Conclusion de l'audit

Le backend RAG est **fonctionnel, testé et correctement isolé** : endpoints complets, quotas, rate limiting, ProblemDetails, confidentialité stricte, contexte personnel/admin, citations validées. Le frontend actuel est un **prototype fonctionnel** :

- il permet de poser une question, consulter l'historique, supprimer une conversation et signaler une réponse ;
- il ne fournit pas l'expérience QA demandée (saisie clavier, compteur, reprise, citations cliquables, fournisseur, suggestions, états d'erreur détaillés) ;
- il n'existe pas d'espace admin QA ;
- le design system ne contient aucun composant conversationnel et présente deux défauts visuels avérés (`.panel`, `.btn-ghost`) ;
- la baseline de tests frontend n'est pas verte (3 échecs de configuration bUnit) et l'assistant n'a aucun test bUnit/E2E.

**Verdict Phase 0** : le périmètre est réalisable sans nouvelle dépendance ni nouvelle route, avec un enrichissement additif optionnel des DTO pour les métadonnées de génération. Les fonctionnalités backend non exposées (scores lexical/vectoriel, forçage du fallback, persistance des évaluations) seront explicitement documentées comme évolutions distinctes, sans invention de route.
