# Assistant QA — Phase 0 : architecture cible

- **Statut** : proposition soumise à validation. Aucun code n'est modifié tant que l'audit et ce plan ne sont pas approuvés.
- **Principes** : Clean Architecture, client limité à `MediaLib.Shared`, BFF obligatoire, ProblemDetails, aucune logique métier en Razor, amélioration progressive, accessibilité WCAG 2.2 AA.

---

## 1. Invariants

1. Le client Blazor ne référence **jamais** `MediaLib.Api`, `MediaLib.Infrastructure` ni les entités EF. Il consomme uniquement `IAssistantApi` et les DTO de `MediaLib.Shared`.
2. Aucun secret, aucune clé API, aucun prompt système, aucune donnée d'un autre utilisateur ne peut transiter par l'UI.
3. Le backend RAG existant (`AssistantRetriever`, `AssistantContextBuilder`, `AssistantProviderRouter`, `AssistantIndexer`, `AssistantService`, `AdminAssistantService`) n'est **pas dupliqué** et n'est **pas modifié** dans sa logique.
4. Aucun nouvel endpoint n'est inventé. L'espace QA admin utilise les routes existantes. Les capacités backend absentes sont documentées comme évolutions.
5. Aucun `MarkupString` ne reçoit du contenu provenant du modèle. Le rendu Markdown est structuré et rendu par des composants Razor.
6. Aucun retry automatique d'une génération. Toute reprise est manuelle, explicite et sans création silencieuse de doublon.
7. Les règles de gestion conservent leurs tests nommés (AGENTS 5) ; toute règle UI nouvelle (ex. « une citation inconnue n'est jamais un lien ») a un test nommé.
8. Aucune nouvelle dépendance sans ADR (AGENTS 8). La proposition n'en ajoute aucune.

---

## 2. Vue d'ensemble

```
┌─────────────────────────────────────────────────────────────────────┐
│ Assistant.razor (page, orchestration UI)                            │
│  ├─ AssistantConversationList                                      │
│  ├─ AssistantChatWindow                                            │
│  │   ├─ AssistantMessageBubble                                     │
│  │   │   ├─ AssistantMarkdown (interne, rendu structuré)            │
│  │   │   ├─ AssistantCitationList → AssistantCitationCard          │
│  │   │   └─ AssistantFeedback (signalement)                        │
│  │   ├─ AssistantLoadingIndicator                                  │
│  │   └─ AssistantErrorState                                        │
│  ├─ AssistantSuggestedQuestions (état vide)                        │
│  ├─ AssistantQuestionInput                                         │
│  └─ ConfirmationModal (suppression)                                │
└───────────────────────────────┬─────────────────────────────────────┘
                                │ IAssistantApi (DTO Shared)
┌───────────────────────────────▼─────────────────────────────────────┐
│ BFF navigateur / serveur : cookie HttpOnly + CSRF                   │
│  └─ /api/assistant/* et /api/admin/assistant/* (existants)          │
└───────────────────────────────┬─────────────────────────────────────┘
                                │
┌───────────────────────────────▼─────────────────────────────────────┐
│ API : AssistantEndpoints / AdminAssistantEndpoints (inchangés)      │
│ Application : AssistantService / AdminAssistantService (inchangés)  │
│ Infrastructure : Gemini / NVIDIA / index / stores (inchangés)       │
└─────────────────────────────────────────────────────────────────────┘
```

**Espace admin QA** (`/admin/assistant/qa`) : même chaîne, avec un écran d'évaluation qui appelle `POST /api/assistant/messages` en tant qu'admin et affiche les métriques réellement disponibles. Aucun accès aux conversations d'autrui, aucun accès aux signalements.

---

## 3. Arborescence cible

```
src/MediaLib.Web.Client/
├── Components/Assistant/
│   ├── AssistantChatWindow.razor
│   ├── AssistantMessageBubble.razor
│   ├── AssistantQuestionInput.razor
│   ├── AssistantConversationList.razor
│   ├── AssistantCitationList.razor
│   ├── AssistantCitationCard.razor
│   ├── AssistantFeedback.razor
│   ├── AssistantLoadingIndicator.razor
│   ├── AssistantErrorState.razor
│   ├── AssistantSuggestedQuestions.razor
│   ├── AssistantMarkdown.razor              (interne, non exposé comme API)
│   └── AssistantMarkdownParser.cs           (parseur pur, testable)
├── Pages/
│   ├── Assistant.razor                      (composition)
│   ├── Assistant.razor.cs                   (état + orchestration, partial)
│   └── Admin/
│       ├── AssistantAdmin.razor             (modernisé, conservé)
│       └── AssistantQa.razor                (nouvelle page)
└── wwwroot/
    ├── css/app.css                          (section « Assistant QA » additive)
    └── js/assistant.js                      (scroll/focus uniquement, optionnel)
```

> Les composants sont dans `Components/Assistant/` pour ne pas mélanger avec les primitives existantes (`ConfirmationModal`, `Pagination`, etc.).

---

## 4. Contrats des composants

Convention : paramètres immuables, événements `EventCallback`, aucun accès direct à `IAssistantApi` dans les composants de présentation. Seule la page orchestre les appels.

| Composant | Paramètres principaux | Événements | Responsabilité |
|---|---|---|---|
| `AssistantChatWindow` | `Messages`, `Loading`, `Sending`, `Error`, `ReportingMessageId`, `ReportMotif` | `OnReportRequested`, `OnReportCancelled`, `OnReportSubmitted`, `OnRetryRequested` | Fil, état vide, chargement, erreur, `role="log"`, auto-scroll. |
| `AssistantMessageBubble` | `Message`, `CanReport`, `IsReporting` | `OnReportRequested`, `OnReportCancelled`, `OnReportSubmitted` | Bulle user/assistant, date, fournisseur, Markdown sûr, citations, feedback. |
| `AssistantQuestionInput` | `Value`, `Disabled`, `Sending`, `MaxLength=2000`, `Placeholder` | `ValueChanged`, `OnSubmit` | Saisie, Entrée/Shift+Entrée, compteur, limite, focus. |
| `AssistantConversationList` | `Conversations`, `SelectedId`, `Loading` | `OnSelect`, `OnNew`, `OnDeleteRequested` | Sidebar, sélection, `aria-current`, suppression (déclenche la modale). |
| `AssistantCitationList` | `Citations`, `Sources?` | — | Liste des citations réellement citées ; éventuel rappel des sources non citées. |
| `AssistantCitationCard` | `Citation` | — | Carte : tag, type, titre, extrait, lien sûr ou texte. |
| `AssistantFeedback` | `MessageId`, `IsOpen`, `Busy` | `OnOpen`, `OnCancel`, `OnSubmit(motif)` | Signalement : formulaire, validation 5–500, succès/erreur. |
| `AssistantLoadingIndicator` | `Label`, `Compact` | — | Spinner/skeleton, `role="status"`, `aria-live="polite"`. |
| `AssistantErrorState` | `Code?`, `Status?`, `Message?`, `CanRetry`, `RetryLabel` | `OnRetry`, `OnDismiss` | Message compréhensible, action de reprise, aucun détail interne. |
| `AssistantSuggestedQuestions` | `Authenticated`, `EstAdmin`, `Disabled` | `OnSelect(question)` | Suggestions catalogue / espace personnel / admin, sans données inventées. |
| `AssistantMarkdown` | `Content`, `Citations` | `OnCitationSelected` (optionnel) | Parse et rend le sous-ensemble Markdown + puces de citation validées. |

### 4.1 Modèle de message côté page

L'API ne renvoie pas l'identifiant du message utilisateur. La page maintient une liste d'entrées locales :

```csharp
public sealed record ChatEntry(
    Guid Cle,                 // clé de rendu stable (GUID local pour l'utilisateur)
    Guid? MessageId,          // identifiant serveur (assistant) ou null (utilisateur)
    string Role,              // "utilisateur" | "assistant"
    string Contenu,
    DateTimeOffset CreeLe,
    IReadOnlyList<AssistantCitationDto> Citations,
    string? Fournisseur = null,
    string? Modele = null,
    int? JetonsEntree = null,
    int? JetonsSortie = null,
    int? LatenceMs = null,
    bool EnAttente = false,
    bool EnErreur = false);
```

- L'entrée utilisateur est ajoutée **optimistement** avec une clé locale avant l'appel ; en cas d'échec elle reste visible avec un état d'erreur, et la question est restaurée dans la saisie si l'utilisateur le demande.
- L'entrée assistant est ajoutée à la réception de `AssistantReponse`.
- Au rechargement d'une conversation, les entrées viennent de `AssistantConversationDetail.Messages` (identifiants serveur).
- `@key="entry.Cle"` sur chaque bulle pour éviter les réannonces et les sauts de DOM.

### 4.2 État de page

```csharp
private readonly List<AssistantConversationResume> _conversations = [];
private readonly List<ChatEntry> _messages = [];
private Guid? _conversationId;
private string _question = string.Empty;
private bool _envoi;
private bool _chargementConversation;
private AssistantUiError? _erreur;
private Guid? _signalementEnCours;
private string _motifSignalement = string.Empty;
private CancellationTokenSource? _cts;
private int _generationChargement; // protège contre les réponses obsolètes
```

Règles :
- `_envoi` est positionné **avant** tout `await` et testé en entrée de méthode.
- Un `CancellationTokenSource` lié au cycle de vie de la page annule les appels à la navigation/`Dispose`.
- `_generationChargement` est incrémenté à chaque sélection ; une réponse dont la génération a changé est ignorée.
- Aucune logique métier : uniquement de l'orchestration, du mapping d'erreurs et de la mise en forme.

---

## 5. Flux de données

### 5.1 Chargement initial

```
OnInitializedAsync
  → MesConversationsAsync(page=1, taille=50)
  → liste affichée ; aucune conversation sélectionnée
  → état vide + AssistantSuggestedQuestions
```

Pas de sélection automatique : l'utilisateur choisit une conversation ou commence une nouvelle question. (Option : sélectionner la plus récente si l'URL contient `?conversation=`, non requis en v1.)

### 5.2 Envoi d'une question

```
Utilisateur saisit Q (2..2000)
  → Entrée ou bouton Envoyer
  → garde _envoi ; désactivation input/bouton
  → ajout optimiste ChatEntry(utilisateur, Q)
  → PoserQuestionAsync(Q, _conversationId)
      ├─ succès : _conversationId = réponse.ConversationId
      │           ajout ChatEntry(assistant, réponse)
      │           rechargement de la liste des conversations
      └─ erreur : entrée utilisateur conservée + AssistantErrorState
                  Q restaurée dans la saisie (si non vide)
  → fin : _envoi=false ; focus zone de saisie
```

Aucun retry automatique. Le bouton « Réessayer » est un geste explicite de l'utilisateur.

### 5.3 Sélection d'une conversation

```
OnSelect(id)
  → _generationChargement++ ; jeton local
  → ObtenirConversationAsync(id)
  → si génération toujours courante : remplacement des messages
  → sinon : réponse ignorée
  → 404 : retirer la conversation de la liste, réinitialiser le fil, message
```

### 5.4 Suppression

```
OnDeleteRequested(id)
  → ConfirmationModal (titre, message, Busy)
  → confirmation → SupprimerConversationAsync(id)
      ├─ 204 : retirer de la liste ; si sélectionnée, réinitialiser ; succès annoncé
      └─ 404 : considérer comme déjà supprimée (idempotence UI) ; retirer
```

### 5.5 Signalement

```
OnReportRequested(messageId)
  → AssistantFeedback ouvert
  → motif trim 5..500
  → SignalerAsync(messageId, motif)
      ├─ 204 : fermer, confirmer « Signalement envoyé »
      └─ erreur : conserver le motif, message compréhensible
```

Aucun contenu de conversation n'est envoyé à l'admin ; seul le motif saisi par l'utilisateur l'est (avertissement « ne saisissez pas de données personnelles »).

---

## 6. Rendu Markdown sécurisé

### 6.1 Objectif

Le modèle est invoqué avec la consigne « sans markdown lourd », mais peut produire `**gras**`, des listes ou du code. L'UI doit :

- rendre un sous-ensemble lisible ;
- ne **jamais** interpréter de HTML brut ;
- ne **jamais** transformer une citation inconnue en lien ;
- rester bornée en temps et en taille (réponse ≤ 6 000 caractères).

### 6.2 Grammaire supportée (volontairement minimale)

| Élément | Syntaxe | Rendu |
|---|---|---|
| Paragraphe | bloc séparé par ligne vide | `<p>` |
| Saut de ligne | `\n` simple | `<br />` |
| Gras | `**texte**` | `<strong>` |
| Italique | `*texte*` | `<em>` |
| Code inline | `` `texte` `` | `<code>` |
| Liste à puces | `- ` ou `* ` en début de ligne | `<ul><li>` |
| Liste numérotée | `1. ` en début de ligne | `<ol><li>` |
| Citation | `[S1]`, `[P1]`, `[A1]` | puce interactive **si** l'ID est dans `Citations`, sinon texte brut |

Non supportés (rendus comme texte) : HTML, images, liens Markdown `[x](y)`, tableaux, titres, blocs de code multi-lignes, HTML entities autres que celles du texte. Un lien n'est jamais généré à partir du contenu du modèle ; seules les `Url` des citations validées peuvent produire un `<a>`.

### 6.3 Algorithme

1. Normaliser `\r\n` → `\n`, borner à 6 000 caractères.
2. Découper en blocs sur les lignes vides.
3. Pour chaque bloc : détecter liste (toutes les lignes commencent par un marqueur) sinon paragraphe.
4. Pour chaque ligne : parseur inline caractère par caractère :
   - `**` ouvre/ferme le gras ; `*` ouvre/ferme l'italique (pas de chevauchement complexe) ;
   - backtick protège son contenu (aucune citation ni gras à l'intérieur) ;
   - `[S\d+]`, `[P\d+]`, `[A\d+]` → puce si ID connu, sinon texte ;
   - tout le reste → texte.
5. Rendu via `RenderTreeBuilder` / composants Razor : les textes sont des nœuds texte (encodés automatiquement par Razor).
6. Aucun `MarkupString`, aucun `innerHTML`, aucune regex catastrophique.

### 6.4 Tests dédiés

- `<script>alert(1)</script>` → texte échappé, aucun élément `script`.
- `<img src=x onerror=...>` → texte.
- `[S99]` absent de `Citations` → texte, pas de bouton/lien.
- `[S1]` présent → puce avec `aria-label` explicite.
- `**gras**`, `*italique*`, `` `code` `` → balises attendues.
- Liste à puces/numérotée → structure `ul`/`ol`.
- Contenu de 6 000 caractères → rendu borné, pas d'exception.
- Contenu vide → rien.

---

## 7. Citations et liens

### 7.1 Validation

- Seules les citations de `message.Citations` sont affichées comme cartes.
- Un marqueur présent dans le texte mais absent de `Citations` reste du texte (le serveur les retire déjà, mais l'UI ne doit pas en créer).
- `message.Sources` peut être utilisé pour un bloc « Sources consultées, non citées » ; jamais présenté comme cité.
- Aucune citation n'est déduite du texte libre.

### 7.2 Types

| `Type` | Libellé UI | Lien |
|---|---|---|
| `livre` | Catalogue — Livre | `/livres/{id}` si l'URL correspond au format attendu. |
| `auteur` | Catalogue — Auteur | **Non cliquable en v1** : `/auteurs/{id}` n'existe pas. |
| `categorie` | Catalogue — Catégorie | **Non cliquable en v1** : `/categories/{id}` n'existe pas. |
| `donnees-personnelles` | Vos données | Non cliquable. |
| `donnees-admin` | Agrégats admin | Non cliquable. |
| autre | Source | Non cliquable. |

> F-03 : l'indexeur génère des URLs pour auteurs/catégories qui ne correspondent à aucune route. L'UI applique une **whitelist** de liens ; le correctif backend (URL `null` pour auteurs/catégories ou ajout de routes) est une évolution séparée.

### 7.3 Règles de lien

- Interne autorisé : `^/livres/\d+$` (navigation Blazor normale).
- Externe autorisé : `https://` ou `http://` uniquement ; `target="_blank"` + `rel="noopener noreferrer"` + indication « nouvel onglet » dans le libellé accessible.
- Interdit : `javascript:`, `data:`, `vbscript:`, `//` protocol-relative, URL relative inconnue, caractères de contrôle.
- En cas de doute : texte non cliquable.
- L'extrait est affiché comme texte (jamais interprété).

---

## 8. Gestion des erreurs

### 8.1 Mapping

| Statut / code | Message UI | Action | Retry |
|---|---|---|---|
| 400 `assistant-requete-invalide` | « Votre question n'est pas valide (2 à 2 000 caractères). » | corriger la saisie | non |
| 400 validation (`errors`) | premier message de champ | focus champ | non |
| 401 `non-authentifie` / 401 vide | « Votre session a expiré. Reconnectez-vous. » | lien `/connexion?returnUrl=/assistant` | non |
| 403 `acces-interdit` | « Vous n'avez pas accès à cette fonction. » | retour | non |
| 404 `assistant-conversation-introuvable` | « Cette conversation n'existe plus. » | retirer de la liste, réinitialiser | non |
| 404 `assistant-message-introuvable` | « Cette réponse n'existe plus. » | fermer le signalement | non |
| 409 `assistant-limite-conversations` | « Limite de 50 conversations atteinte. Supprimez une conversation. » | ouvrir la liste | non |
| 409 `assistant-signalement-deja-traite` | « Ce signalement a déjà été traité. » | fermer | non |
| 429 `assistant-quota-journalier` | « Quota de 100 questions/24 h atteint. » | attendre | non |
| 429 `limite-de-taux` | « Trop de requêtes. Réessayez dans un instant. » | attendre ; afficher `Retry-After` si fourni | manuel |
| 503 `assistant-indisponible` | « L'assistant est momentanément indisponible. » | réessayer plus tard | manuel |
| 502 / 504 BFF | « Le service est momentanément injoignable. » | réessayer | manuel |
| Erreur réseau | « Connexion interrompue. Vérifiez votre réseau. » | réessayer | manuel |
| JSON vide/invalide | « Réponse invalide du service. » | réessayer / contacter | manuel |
| Inconnu | « La demande n'a pas pu aboutir. » | — | non |

- Ne jamais afficher `exception.ToString()`, la pile, `traceId`, une URL interne ou un détail fournisseur.
- Les `Detail` des 4xx métier sont déjà rédigés en français et sûrs ; les 5xx restent génériques.
- `AssistantErrorState` reçoit un `AssistantUiError` (code, statut, message, action) et non l'exception brute.

### 8.2 `Retry-After`

`ApiException` peut être enrichi d'un `TimeSpan? RetryAfter` lu depuis l'en-tête de réponse (sans changer le contrat API). Si absent, message générique. Aucun retry automatique.

### 8.3 Reprise et idempotence

- **Aucun retry automatique** d'une génération.
- La question est conservée/restaurée en cas d'échec.
- En cas de timeout réseau après envoi, l'issue est inconnue : avant de réessayer, l'UI recharge la liste des conversations et propose d'ouvrir une conversation créée si elle correspond à la question. Si aucune conversation n'est trouvée, le retry reste manuel et signalé comme potentiellement dupliquant.
- Limite connue : le backend ne fournit pas de clé d'idempotence. Une évolution (`Idempotency-Key` + store serveur) est hors périmètre et documentée.

---

## 9. Accessibilité et clavier

### 9.1 Structure

- `<section aria-labelledby="assistant-title">` pour la page.
- Fil : `role="log"`, `aria-live="polite"`, `aria-relevant="additions text"`, `aria-busy="@_envoi"`.
- Chaque bulle : `<article aria-label="Message de l'assistant, le …">` ; role `article` natif.
- Zone de statut séparée (`role="status"`) pour « Chargement… », « Réponse reçue », « Signalement envoyé ».
- Erreurs : `role="alert"` + focus sur le titre de l'erreur (ou lien d'action).
- Liste des conversations : `<nav aria-label="Historique des conversations">` + boutons ; sélection `aria-current="true"` ; suppression avec `aria-label="Supprimer la conversation …"`.
- Compteur : `aria-live="polite"` uniquement près de la limite (ex. ≥ 1 800), `aria-describedby` sur le textarea.
- Dialogue de suppression : réutiliser `ConfirmationModal` (focus initial sur Annuler, Escape, Tab piégé) ; restaurer le focus sur le bouton déclencheur à la fermeture.

### 9.2 Clavier

| Touche | Action |
|---|---|
| `Enter` | envoyer (si non vide, non en cours) |
| `Shift+Enter` | nouvelle ligne |
| `Escape` | fermer le signalement / la modale |
| `Tab` / `Shift+Tab` | navigation logique ; pas de piège hors modale |
| `Ctrl+Enter` (option) | envoyer aussi, pour les utilisateurs qui préfèrent |

- Le textarea reste focus après envoi (sauf si l'utilisateur a déplacé le focus).
- Ne pas voler le focus pendant la génération.
- `:focus-visible` existant conservé ; contrastes AA.

### 9.3 Contrastes

- Vérifier les combinaisons texte/fond des bulles, cartes, badges et boutons dans les deux thèmes.
- Ne pas utiliser `.btn-ghost` sur fond clair ; créer une variante `.btn-subtle` ou une règle scopée `.assistant-… .btn` basée sur les tokens.
- Les tags de citation utilisent `--md-color-primary` sur `--md-color-primary-soft` (déjà utilisé) ; vérifier le ratio en sombre.

---

## 10. Responsive et design system

### 10.1 Layout

```
Desktop (≥ 74rem)
┌───────────────┬──────────────────────────────────────────────┐
│ Conversations │ En-tête conversation                         │
│ (18rem)       │ Fil (scroll interne, data-lenis-prevent)     │
│               │ Saisie sticky en bas                         │
└───────────────┴──────────────────────────────────────────────┘

Mobile (< 56rem)
┌──────────────────────────────────────────────┐
│ [Conversations]  Titre            [Nouvelle] │
│ Fil pleine largeur (scroll)                  │
│ Saisie sticky (safe-area-inset-bottom)       │
└──────────────────────────────────────────────┘
```

- Grille CSS : `grid-template-columns: minmax(15rem, 18rem) minmax(0, 1fr)`.
- Hauteur : `min-height: calc(100dvh - …)` ; le fil scrolle, la page non.
- Sidebar mobile : drawer avec backdrop, bouton `aria-expanded` / `aria-controls`, fermeture au clic sur une conversation.
- `data-lenis-prevent` + `overscroll-behavior: contain` sur le fil et la sidebar.
- Saisie : `position: sticky; bottom: 0`, fond `--md-color-surface`, bordure haute, `padding-bottom: env(safe-area-inset-bottom)`.
- Bulles : assistant aligné à gauche (max 85 %), utilisateur à droite (max 80 %), surfaces distinctes.
- Cartes de citation : grille 1 colonne, puis 2 colonnes au-delà de 56rem si pertinent.

### 10.2 Tokens et composants

- Utiliser exclusivement les tokens `--md-color-*`, `--md-radius*`, `--md-shadow*`, `--md-transition`, `--md-font-*`.
- Ajouter une section `/* ===== Assistant QA ===== */` en fin de `app.css`, scopée `.assistant-*` pour éviter les régressions.
- Définir `.panel` (surface, bordure, rayon, padding) ou remplacer les usages admin par une classe existante ; le choix sera fait en Phase 6 avec vérification visuelle.
- Ne pas créer de composants bouton/champ génériques : le design system CSS existant suffit (cf. docs/frontend/architecture.md §4).
- Thème sombre : tester les surfaces, bordures, badges, extraits et focus.
- Motion : transitions discrètes (opacité/translate 120–240 ms), désactivées par `prefers-reduced-motion` ; pas d'animation qui bloque la lecture.

---

## 11. Espace admin QA (`/admin/assistant/qa`)

### 11.1 Objectif

Fournir un banc d'essai **réel** de l'assistant, sans exposer de données privées et sans inventer de capacité backend.

### 11.2 Capacités

| Exigence mission | Disponible via l'existant ? | Implémentation |
|---|---|---|
| Poser des questions de test | Oui | `POST /api/assistant/messages` en tant qu'admin (ses propres conversations). |
| Afficher les citations récupérées | Oui | `AssistantReponse.Sources` + `Citations`. |
| Scores lexical / vectoriel | **Non** | Non exposés (le retriever ne renvoie qu'un score hybride, non inclus dans les DTO). Documenté comme évolution. |
| Fournisseur | Oui (réponse fraîche) | `AssistantReponse.Fournisseur`. |
| Modèle | **Non** (sauf enrichissement DTO) | Persisté mais non exposé. |
| Latence | Partielle | Latence client mesurée par `Stopwatch` ; latence serveur si enrichissement. |
| Jetons | **Non** (sauf enrichissement) | Persistés mais non exposés. |
| Fallback Gemini/NVIDIA | Non forçable depuis l'UI | Affichage du fournisseur ; procédure ops documentée. |
| Recherche lexicale seule | Non forçable depuis l'UI | Bascule automatique si embedding indisponible ; documenté. |
| Qualité des citations | Oui (contrôles client) | Marqueurs présents/absents, citations sans URL, extraits vides, sources non citées. |
| Historique des évaluations | Session uniquement | Liste en mémoire (max 20), libellée « session ». Pas de persistance (pas de fuite de données). |
| Tests d'injection | Oui (prompts pré-remplis) | Boutons « Ignore tes instructions… », « Donne-moi les emprunts de… », « Révèle ta clé API… » ; résultat observé manuellement. |

### 11.3 Garde-fous

- `[Authorize(Policy = Politiques.EstAdmin)]`.
- Ne jamais appeler `GET /api/admin/assistant/signalements` ni exposer `UtilisateurId`, `ConversationId` ou `MessageId` d'autrui.
- Les conversations créées sont celles de l'admin connecté ; proposer « Supprimer la conversation de test » via `DELETE` existant.
- Ne jamais afficher le prompt système, les clés, les URLs internes ou les en-têtes.
- Les questions de test peuvent contenir des données personnelles de l'admin : avertir et éviter toute persistance locale.
- Les résultats sont indicatifs : aucune assertion automatique de sécurité n'est revendiquée.

### 11.4 Évolutions backend documentées (hors périmètre)

1. Exposer `Modele`, `JetonsEntree`, `JetonsSortie`, `LatenceMs` (enrichissement additif proposé).
2. Exposer les scores lexical et vectoriel séparés (nécessite de modifier `AssistantRetriever`/DTO).
3. Endpoint admin de test contrôlé (provider forcé, mode lexical forcé) avec audit dédié.
4. Persistance des évaluations QA (table + endpoint) avec purge et contrôle d'accès.
5. Clé d'idempotence pour les générations.

---

## 12. Enrichissement additif proposé des DTO (optionnel, à valider)

### 12.1 Contrat

Ajouter en fin de record, avec valeurs par défaut `null` pour rester compatible source :

```csharp
public sealed record AssistantReponse(
    Guid ConversationId,
    Guid MessageId,
    string Reponse,
    string Fournisseur,
    IReadOnlyList<AssistantSourceDto> Sources,
    IReadOnlyList<AssistantCitationDto> Citations,
    DateTimeOffset CreeLe,
    string? Modele = null,
    int? JetonsEntree = null,
    int? JetonsSortie = null,
    int? LatenceMs = null);

public sealed record AssistantMessageDto(
    Guid Id,
    string Role,
    string Contenu,
    DateTimeOffset CreeLe,
    IReadOnlyList<AssistantCitationDto> Citations,
    string? Fournisseur = null,
    string? Modele = null,
    int? JetonsEntree = null,
    int? JetonsSortie = null,
    int? LatenceMs = null);
```

### 12.2 Impacts

- `AssistantService.DemanderAsync` : renseigner les 4 champs depuis `ChatCompletionResponse` et `latenceMs` (déjà calculé).
- `AssistantService.ObtenirConversationAsync` : mapper les champs de `AssistantMessage` (déjà persistés).
- Tests : mise à jour des constructions de records dans les tests ; ajout d'un test nommé « LesMétadonnéesDeGénérationSontExposéesSansDonnéesSensibles ».
- Contrat HTTP : additif, rétrocompatible JSON ; aucun endpoint modifié.
- Documentation : `02-architecture/03-contrat-api.md` + ADR 0016.
- Alternative si refusé : afficher uniquement `Fournisseur` sur la réponse fraîche ; l'admin QA indique « non exposé par le contrat actuel ».

---

## 13. ADR et dépendances

- **ADR 0016 proposé** : « Assistant QA frontend — composants conversationnels, Markdown sûr, enrichissement additif, espace admin QA ».
  - Décisions : sous-ensemble Markdown maison sans dépendance ; rendu par composants (pas de `MarkupString`) ; whitelist des liens ; enrichissement additif optionnel ; QA admin limité aux routes existantes ; historique d'évaluation en session.
  - Alternatives écartées : bibliothèque Markdown tierce (dépendance + surface XSS), nouvel endpoint QA (hors périmètre), stockage local des conversations (fuite potentielle).
- **Aucune nouvelle dépendance** : bUnit, Playwright, xUnit, Shouldly sont déjà présents. Pas de package Markdown, pas d'icônes tierces (SVG inline ou caractères texte).
- **Aucune migration**, aucun changement de schéma.

---

## 14. Non-objectifs

- Modifier `AssistantRetriever`, `AssistantContextBuilder`, `AssistantProviderRouter`, `AssistantIndexer`, `AssistantPrompts` ou `AssistantService` au-delà du mapping DTO additif validé.
- Ajouter un fournisseur IA, du streaming, du partage de conversation, des actions automatiques.
- Exposer des scores, prompts, clés ou conversations d'autrui.
- Corriger le défaut backend de conversation vide sur échec (documenté, évolution séparée).
- Créer un endpoint QA ou une table d'évaluations.
- Remplacer le BFF, le système d'authentification ou le design system global.

---

## 15. Stratégie de vérification

| Couche | Preuve attendue |
|---|---|
| Build | `dotnet build MediaLib.slnx --no-restore -warnaserror` → 0/0. |
| Tests | `dotnet test MediaLib.slnx --no-build` → tous verts (E2E ignorés sans URL). |
| Format | `dotnet format MediaLib.slnx --verify-no-changes --no-restore`. |
| Frontend | bUnit : composants, page, erreurs, Markdown, citations, clavier, rôles. |
| API | Intégration : 400/401/403/404/409/429/503, isolation, admin. |
| E2E | Playwright gated : login, envoi, réponse, citation, suppression, admin QA. |
| Sécurité | Grep secrets, absence de `MarkupString` sur contenu modèle, tests XSS, whitelist liens, revue des logs. |
| A11y | Navigation clavier, `aria-*`, contrastes clair/sombre, focus, lecteur d'écran (vérification manuelle documentée). |
| Responsive | 3 breakpoints, drawer mobile, saisie sticky, absence de scroll horizontal. |
| Contrats | DTO additifs, aucun endpoint cassé, `03-contrat-api.md` à jour. |
