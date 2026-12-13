# Assistant QA — Phase 8 : rapport d'implémentation

- **Statut** : implémenté et vérifié le 2026-12-13.
- **Périmètre** : expérience membre `/assistant`, banc d'essai admin `/admin/assistant/qa`, composants conversationnels, rendu Markdown sûr, gestion explicite des erreurs, accessibilité et responsive.
- **Références** : `docs/assistant-qa/01-audit.md`, `02-architecture.md`, `03-plan.md`, ADR 0016, ADR 0014, ADR 0013, `AGENTS.md`.

---

## 1. Ce qui a été livré

| Domaine | Livrable |
|---|---|
| Expérience membre | Page `/assistant` reconstruite en composition + orchestration, saisie clavier, compteur 2 000, historique, suppression confirmée, reprise manuelle, signalement. |
| Réponses | Markdown borné rendu en composants Razor, citations validées côté serveur, métadonnées fournisseur/modèle/latence/jetons. |
| Suggestions | Questions catalogue, personnelles (après authentification) et admin, sans donnée inventée. |
| Erreurs | Mapper unique 400/401/403/404/409/429/502/503/504/réseau/JSON, message + action, aucun détail interne. |
| Admin QA | Route `/admin/assistant/qa` réservée aux admins, métriques réelles, qualité des citations, presets d'injection, historique de session. |
| Design | Section CSS scopée `.assistant-*`, responsive, thèmes clair/sombre par tokens, focus visible, `prefers-reduced-motion`. |
| Tests | bUnit composants/parseur/API client, intégration API 400/409/429/401/503, E2E assistant gated, baseline bUnit corrigée. |
| Documentation | Ce document, `05-tests.md`, `06-security-review.md`, `07-final-report.md`, ADR 0016, journal. |

### 1.1 Invariants respectés

- Le client ne référence que `MediaLib.Shared` + `IAssistantApi` ; aucun accès à `MediaLib.Api`, `MediaLib.Infrastructure` ou aux entités EF.
- Aucune logique RAG dupliquée : `AssistantRetriever`, `AssistantContextBuilder`, `AssistantProviderRouter`, `AssistantIndexer` et les services serveur sont inchangés.
- Aucun endpoint nouveau, aucune migration, aucun schéma modifié.
- Aucune dépendance ajoutée pour le frontend assistant. Le rendu Markdown est interne (ADR 0016).
- Aucun `MarkupString` ni `innerHTML` avec du contenu modèle.
- Aucun retry automatique : la reprise est un geste explicite.

---

## 2. Fichiers créés ou modifiés

### 2.1 Contrat partagé et application

| Fichier | Changement |
|---|---|
| `src/MediaLib.Shared/Dto/AssistantDto.cs` | Ajout additif en fin de record de `Modele`, `JetonsEntree`, `JetonsSortie`, `LatenceMs` sur `AssistantReponse` et `AssistantMessageDto` (valeurs par défaut `null`). |
| `src/MediaLib.Application/Services/AssistantService.cs` | Mapping de ces quatre champs dans `DemanderAsync` et `ObtenirConversationAsync`. Aucun autre comportement modifié. |
| `tests/MediaLib.Api.IntegrationTests/AssistantEndpointsTests.cs` | Vérification que les métadonnées sont exposées sans prompt, clé ni donnée interne. |

Le contrat JSON reste rétrocompatible : les nouveaux champs sont optionnels et ignorés par les consommateurs existants.

### 2.2 Composants Blazor

Répertoire `src/MediaLib.Web.Client/Components/Assistant/` :

| Fichier | Rôle |
|---|---|
| `AssistantChatWindow.razor` | Fil `role="log"`, état vide, chargement, messages, suggestions, auto-scroll respectant `prefers-reduced-motion`. |
| `AssistantMessageBubble.razor` | Bulle utilisateur/assistant, date, fournisseur/modèle/latence, Markdown, citations, feedback, action « Réessayer ». |
| `AssistantQuestionInput.razor` | Zone de saisie, compteur, maximum 2 000, `Entrée`/`Maj+Entrée` via interop, focus. |
| `AssistantConversationList.razor` | Historique, sélection `aria-current`, nouvelle conversation, suppression confirmée, drawer mobile. |
| `AssistantCitationList.razor` | Citations réellement renvoyées par le serveur + sources non citées. |
| `AssistantCitationCard.razor` | Tag, type, titre, extrait, lien sûr ou texte. |
| `AssistantFeedback.razor` | Signalement 5–500 caractères, avertissement données personnelles, succès/erreur. |
| `AssistantLoadingIndicator.razor` | Statut nommé, `role="status"`, `aria-live="polite"`. |
| `AssistantErrorState.razor` | Message, aide, action de reconnexion/reprise, fermeture. |
| `AssistantSuggestedQuestions.razor` | Suggestions catalogue, personnelles (si authentifié), admin (si admin). |
| `AssistantMarkdown.razor` / `AssistantMarkdownInline.razor` | Rendu structuré du sous-ensemble Markdown et des marqueurs de citation. |
| `AssistantMarkdownParser.cs` | Parseur pur, borné à 6 000 caractères, sans HTML ni génération de lien. |
| `AssistantLinkPolicy.cs` | Whitelist des URLs de citation. |
| `AssistantErrorMapper.cs` | Traduction des exceptions en erreurs utilisateur. |
| `AssistantUiError.cs` | Modèle d'erreur d'interface. |
| `AssistantChatEntry.cs` | Entrée de fil locale (clé stable, rôle, contenu, citations, sources, métadonnées, erreur). |
| `AssistantEvaluationSession.cs` | Constat objectif d'une génération pour le banc admin. |

### 2.3 Pages et assets

| Fichier | Changement |
|---|---|
| `src/MediaLib.Web.Client/Pages/Assistant.razor` | Composition de la page membre, `[Authorize]`, `InteractiveAuto`. |
| `src/MediaLib.Web.Client/Pages/Assistant.razor.cs` | État, chargement, envoi gardé, sélection avec garde de génération, suppression, signalement, reprise, `CancellationTokenSource`. |
| `src/MediaLib.Web.Client/Pages/Admin/AssistantQa.razor` | Banc d'essai admin, `[Authorize(Policy = Politiques.EstAdmin)]`. |
| `src/MediaLib.Web.Client/Pages/Admin/AssistantQa.razor.cs` | Orchestration des évaluations, métriques, historique de session, limites explicites. |
| `src/MediaLib.Web.Client/NavMenu.razor` | Lien admin « Banc d'essai assistant ». |
| `src/MediaLib.Web.Client/wwwroot/js/assistant.js` | `initQuestionInput`, `disposeQuestionInput`, `scrollToEnd` ; aucune donnée métier. |
| `src/MediaLib.Web.Client/wwwroot/css/app.css` | Bloc additif `/* ===== Assistant documentaire ===== */` : layout, sidebar/drawer, bulles, citations, saisie, états, responsive, dark, reduced motion. |
| `src/MediaLib.Web/Program.cs` | `AddAuthenticationStateSerialization()` ajouté à la chaîne `AddRazorComponents` : l'état d'authentification rendu côté serveur est sérialisé vers le WebAssembly. Correctif requis par le parcours assistant (voir §4). |

### 2.4 Tests et décisions

- `tests/MediaLib.Web.Tests/AssistantMarkdownTests.cs`
- `tests/MediaLib.Web.Tests/AssistantComponentsTests.cs`
- `tests/MediaLib.Web.Tests/AssistantApiTests.cs`
- `tests/MediaLib.Web.Tests/AssistantPagesTests.cs`
- `tests/MediaLib.Web.Tests/PrimitivesTests.cs` (correction test-only de la baseline bUnit)
- `tests/MediaLib.Api.IntegrationTests/AssistantEndpointsTests.cs`
- `tests/MediaLib.E2E/ParcoursNominauxTests.cs` (parcours assistant gated)
- `03-decisions/0016-assistant-qa-frontend.md`

---

## 3. Comportements implémentés

### 3.1 Saisie et envoi

- `Entrée` soumet, `Maj+Entrée` insère une nouvelle ligne ; la composition IME est ignorée par le gestionnaire JS.
- Le compteur affiche `n / 2000` et signale l'approche de la limite ; la valeur est tronquée à 2 000 côté composant, en plus de `maxlength`.
- La question doit contenir entre 2 et 2 000 caractères après `Trim`.
- Le bouton est désactivé si la saisie est vide, trop courte, ou pendant un envoi.
- La double soumission est bloquée par le drapeau `_envoi`, positionné avant tout `await`.
- Un `CancellationTokenSource` lié à la page annule les appels à la navigation ou à la disposition.

### 3.2 Fil et reprise

- La question est ajoutée de façon optimiste avec une clé locale stable.
- En cas de succès, la réponse serveur est ajoutée et l'historique est rechargé silencieusement.
- En cas d'échec, la question reste visible dans le fil, marquée en erreur, avec un bouton « Réessayer » ; la reprise recharge d'abord l'historique puis rejoue la question. Aucun renvoi automatique.
- La sélection d'une conversation utilise un compteur de génération : une réponse arrivée après une autre sélection est ignorée.
- Une conversation supprimée ou introuvable (404) est retirée de l'historique ; une suppression déjà effectuée est traitée comme idempotente.

### 3.3 Markdown et citations

- Le parseur reconnaît paragraphes, sauts de ligne, gras, italique, code inline, listes à puces et numérotées, et les marqueurs `[S#]`, `[P#]`, `[A#]`.
- Le HTML brut reste du texte ; aucun lien Markdown n'est interprété.
- Un marqueur n'est mis en évidence que s'il correspond à une citation renvoyée par le serveur ; un marqueur inconnu reste du texte.
- Seules les URLs `/livres/{id}` (route existante) et `http(s)://` absolues sont cliquables. `javascript:`, `data:`, `vbscript:`, `//`, les routes absentes (`/auteurs/...`, `/categories/...`) et les caractères de contrôle restent du texte.
- Les liens externes portent `target="_blank"` et `rel="noopener noreferrer"`.

### 3.4 Erreurs

Le mapper produit un message et, lorsque pertinent, une action :

| Cas | Message / action |
|---|---|
| 400 | Premier message de validation ou consigne 2–2 000 caractères. |
| 401 | Lien `/connexion?returnUrl=...` avec URL encodée. |
| 403 | Accès refusé, sans détail interne. |
| 404 | Conversation ou message disparu ; retrait de l'historique. |
| 409 | Limite de 50 conversations ou signalement déjà traité. |
| 429 | Quota de 100 questions/24 h ou pression temporaire avec reprise. |
| 502/503/504 | Service indisponible ou trop lent, reprise manuelle. |
| Réseau / JSON | Message dédié, reprise possible. |
| Autre 5xx | Message générique ; jamais de pile, de `traceId` ni de `Detail` serveur. |

### 3.5 Admin QA

- Route protégée par `Politiques.EstAdmin` ; l'API reste la barrière d'autorisation.
- Utilise uniquement les routes existantes de l'assistant, avec la session de l'admin connecté.
- Affiche les métadonnées réellement renvoyées : fournisseur, modèle, latence, jetons entrée/sortie, nombre de citations et de sources.
- Analyse la qualité observable : marqueurs détectés, marqueurs hors citations, liens cliquables, liens rejetés, réponse vide.
- Presets d'injection et de question hors catalogue : ils remplissent la saisie, sans envoi automatique.
- Historique en mémoire de session, 20 entrées maximum, bouton « Vider » ; aucune persistance.
- Les capacités absentes (scores séparés, forçage lexical/fallback, persistance) sont affichées comme limites, jamais simulées.

### 3.6 Design et accessibilité

- Layout desktop sidebar + conversation ; mobile en drawer avec voile et bouton de fermeture.
- Fil et sidebar portent `data-lenis-prevent` et `overscroll-behavior: contain`.
- `role="log"`, `aria-live="polite"`, `aria-busy`, `role="status"`, `role="alert"`, `aria-current`, labels explicites.
- Focus visible global et sur les contrôles assistant ; retour du focus à la saisie après envoi ou suggestion.
- Thèmes clair/sombre via les tokens existants ; aucun texte codé en dur pour les couleurs.
- `prefers-reduced-motion` : le scroll devient instantané et les transitions sont neutralisées par les règles globales.

---

## 4. Écarts assumés par rapport au plan

| Écart | Raison | Conséquence |
|---|---|---|
| La question échouée n'est pas recopiée dans la zone de saisie ; elle reste dans le fil avec « Réessayer ». | Évite un doublon visuel entre le brouillon et le message déjà affiché, et conserve l'action explicite. | L'exigence « la question n'est pas perdue » est satisfaite par le message persistant et la reprise. |
| Les tests de page sont consolidés dans `AssistantPagesTests.cs` et les composants dans `AssistantComponentsTests.cs`, au lieu d'un fichier par composant. | Réduit la dispersion tout en gardant des noms de tests métier. | Matrice de traçabilité dans `05-tests.md`. |
| Le parcours E2E admin n'est pas automatisé. | Le parcours admin exige un compte admin seedé et des fournisseurs ; l'E2E assistant membre est déjà gated. | Le rôle et les limites admin sont couverts par bUnit + inspection ; évolution documentée. |
| Aucun test navigateur multi-breakpoints automatisé. | Pas d'outil de capture visuelle dans la stack actuelle ; vérification statique CSS et E2E clavier. | Vérification manuelle restante, listée dans `05-tests.md`. |
| L'indexeur émet toujours `/auteurs/{id}` et `/categories/{id}`. | Correction backend hors périmètre frontend. | Ces liens ne sont pas cliquables ; évolution backend à planifier. |
| `AddAuthenticationStateSerialization()` ajouté côté hôte (`MediaLib.Web/Program.cs`). | Correctif de régression, pas une évolution : le correctif WASM (suppression de `RootComponents.Add<App>("#app")`) a rendu la bascule SSR → WebAssembly réellement effective. Sans sérialisation, l'état d'authentification n'était pas transmis au WASM : la navigation basculait en « non connecté » et les pages `[Authorize]` dont l'assistant redevenaient inaccessibles après bascule. Vérifié par diagnostic Playwright : le HTML serveur contenait « Mes emprunts », le DOM après bascule non. | La page assistant reste utilisable après le passage en WASM. Le mécanisme est celui documenté par Microsoft pour les Blazor Web Apps ; seuls le nom et le rôle sont sérialisés (défaut), aucun jeton ni claim sensible. |
| Aides E2E : `SeConnecterCommeMembreAsync` (clic rejoué jusqu'à la navigation effective) et attente de `.book-card` pour le catalogue. | En rendu Auto, un clic peut être perdu pendant la bascule SSR → WASM ; l'ancienne assertion catalogue cherchait le mot « livre », absent de la copie actuelle (« ouvrages ») et des titres seedés — échec préexistant. | Tests uniquement : aucun contournement applicatif, aucun test désactivé. |

---

## 5. Configuration et exploitation

- Les clés fournisseur restent hors dépôt : `Assistant:GeminiApiKey` et `Assistant:NvidiaApiKey` via User Secrets ou variables d'environnement.
- Sans clé ou en panne des deux fournisseurs, l'API renvoie 503 `assistant-indisponible` ; l'UI propose une reprise manuelle.
- Le rate limit (20/min/utilisateur) et le quota (100 questions/24 h) sont appliqués côté API ; l'UI explique le 429.
- Les E2E restent gated par `E2E_BASE_URL` ; sans application démarrée, ils sont `Skipped`, jamais simulés.

---

## 6. Conclusion

L'implémentation respecte les invariants de l'audit : le backend RAG n'est pas dupliqué, le client reste sur les contrats partagés, aucun endpoint n'est inventé et aucun secret ne transite par l'interface. Les limites restantes sont explicitement visibles dans l'UI admin et dans `07-final-report.md` ; elles relèvent d'évolutions backend ou de vérifications manuelles, pas de fonctionnalités simulées.
