# Assistant QA — Phase 0 : plan d'implémentation

- **Statut** : proposition. **Aucune phase d'implémentation ne démarre avant validation explicite de l'audit et de ce plan.**
- **Références** : `docs/assistant-qa/01-audit.md`, `docs/assistant-qa/02-architecture.md`, ADR 0014, ADR 0013, AGENTS.md.
- **Règle** : chaque phase suit la boucle Inspecter → Dépendances → Planifier → Implémenter → Compiler → Tester → Corriger → Régressions → Documenter → Preuve. Une phase n'est validée que si ses critères d'acceptation et les commandes de vérification passent.

---

## 1. Décisions à valider avant la Phase 1

| ID | Décision | Recommandation | Impact si refus |
|---|---|---|---|
| D1 | Enrichissement **additif** de `AssistantReponse` et `AssistantMessageDto` avec `Modele`, `JetonsEntree`, `JetonsSortie`, `LatenceMs` (paramètres optionnels en fin de record). | **Oui** — valeurs déjà persistées, aucun endpoint nouveau, rétrocompatible JSON. | L'UI n'affiche que `Fournisseur` sur une réponse fraîche ; l'admin QA documente « non exposé ». |
| D2 | Rendu Markdown par **sous-ensemble maison** rendu en composants Razor, sans package, sans `MarkupString`. | **Oui** — zéro dépendance, surface XSS maîtrisée, testable. | Rester en texte brut (`pre-wrap`) ; l'exigence « Markdown sécurisé » n'est pas satisfaite visuellement. |
| D3 | Corriger les **3 tests bUnit préexistants** (test-only : `AddAuthorization()`, fake `IBffBrowserClient`). | **Oui** — baseline verte obligatoire, aucun test désactivé. | La validation finale reste rouge sur des tests préexistants. |
| D4 | Admin QA limité aux **routes existantes** + historique d'évaluation **en session** ; scores/fallback forcé/persistance documentés comme évolutions. | **Oui** — respecte « ne pas inventer de route ». | Aucune alternative sans nouveau backend. |
| D5 | Créer l'**ADR 0016** au début de la Phase 1 (portée QA, Markdown sûr, enrichissement, absence de dépendance/route). | **Oui** — AGENTS 6/8. | Décision non tracée. |
| D6 | Suppression de conversation via `ConfirmationModal` existant ; reprise manuelle uniquement, jamais de retry automatique. | **Oui** — exigence explicite. | Risque de doublons et d'expérience incohérente. |

> Tant que D1–D6 ne sont pas validées, la Phase 0 reste la seule phase exécutée.

---

## 2. Vue d'ensemble des phases

| Phase | Objectif | Livrables principaux | Critère de sortie |
|---|---|---|---|
| 0 | Audit | `01-audit.md`, `02-architecture.md`, `03-plan.md` | Validation utilisateur |
| 1 | Expérience QA membre | Composants de base, page `/assistant` reconstruite, saisie clavier, compteur, liste conversations, suppression confirmée, envoi/reprise | Build + bUnit composants + parcours manuel |
| 2 | Réponses intelligentes | `AssistantMessageBubble`, `AssistantMarkdown`, citations, fournisseur, feedback, enrichissement DTO (si D1) | Tests XSS/citations + build |
| 3 | Suggestions | `AssistantSuggestedQuestions` catalogue/personnel/admin | Tests de gating + rendu |
| 4 | Erreurs | `AssistantErrorState`, mapper, 400/401/403/404/409/429/503/502/504/réseau/JSON | Tests de mapping + build |
| 5 | Admin QA | `/admin/assistant/qa`, métriques, checklist citations, presets d'injection, historique session | Tests rôle/rendu + doc des limites |
| 6 | Design system | CSS scopée, responsive, dark, focus, contrastes, motion, correction `.panel`/`.btn-ghost` | Vérification visuelle 3 breakpoints + AA |
| 7 | Tests | bUnit, client API, intégration 400/409/429, E2E assistant, correction baseline | Tous les tests verts |
| 8 | Validation finale | `04-implementation.md`, `05-tests.md`, `06-security-review.md`, `07-final-report.md` | Build/test/format/verify + preuves |

L'ordre 1 → 2 → 3 → 4 → 5 → 6 → 7 → 8 est séquentiel. La Phase 6 peut être entamée de façon incrémentale dès la Phase 1 (styles de base) puis finalisée après la Phase 5.

---

## 3. Phase 1 — Expérience QA membre

### 3.1 Tâches

1. **ADR 0016** (si D5 validée) : décisions, alternatives, conséquences.
2. Créer `Components/Assistant/` et les composants de structure :
   - `AssistantConversationList.razor`
   - `AssistantChatWindow.razor`
   - `AssistantQuestionInput.razor`
   - `AssistantLoadingIndicator.razor`
   - `AssistantEmptyState` (ou état vide dans `AssistantChatWindow`)
3. Scinder `Pages/Assistant.razor` :
   - `Assistant.razor` : composition, `@page`, `@attribute [Authorize]`, `@rendermode InteractiveAuto`.
   - `Assistant.razor.cs` : état, chargement, envoi, suppression, signalement, annulation, focus.
4. Reconstruire la page :
   - layout sidebar + chat + saisie (styles de base) ;
   - liste des conversations (50 max, dates, compteur de messages, sélection `aria-current`) ;
   - nouvelle conversation ;
   - suppression via `ConfirmationModal` ;
   - saisie : `Enter` envoie, `Shift+Enter` nouvelle ligne, compteur `n/2000`, limite visuelle, bouton désactivé pendant l'envoi ;
   - ajout optimiste du message utilisateur, ajout de la réponse, rechargement de l'historique ;
   - conservation/restauration de la question en cas d'échec ;
   - `CancellationTokenSource` + garde de génération pour les chargements.
5. Ajouter `wwwroot/js/assistant.js` **uniquement si nécessaire** pour :
   - scroll vers le dernier message (`scrollToEnd`) ;
   - focus de la zone de saisie après envoi ;
   - respect de `prefers-reduced-motion`.
   Sinon, utiliser `ElementReference.FocusAsync` et une ancre DOM.
6. Tests bUnit :
   - `AssistantQuestionInput` : Entrée, Shift+Entrée, compteur, maximum, désactivation.
   - `AssistantConversationList` : sélection, nouvelle, suppression demandée, `aria-current`.
   - `AssistantChatWindow` : vide, chargement, messages, `role=log`, `aria-busy`.
   - Page : double soumission bloquée, question conservée en erreur, sélection asynchrone sans écrasement.
7. Documentation : mise à jour de `docs/frontend/architecture.md` (ligne assistant) et `08-resultats/journal.md` en fin de phase.

### 3.2 Fichiers touchés

- `src/MediaLib.Web.Client/Pages/Assistant.razor`, `Assistant.razor.cs` (nouveau).
- `src/MediaLib.Web.Client/Components/Assistant/*` (nouveaux).
- `src/MediaLib.Web.Client/wwwroot/css/app.css` (section additive).
- `src/MediaLib.Web.Client/wwwroot/js/assistant.js` (optionnel).
- `tests/MediaLib.Web.Tests/Assistant/*` (nouveaux).
- `03-decisions/0016-*.md` (si validé).

### 3.3 Critères d'acceptation

- [ ] Envoi à `Enter`, nouvelle ligne à `Shift+Enter`, sans perte de focus.
- [ ] Compteur de caractères visible et borné à 2 000 ; bouton désactivé si vide/envoi.
- [ ] Double clic/Entrée répétée ne produit qu'un appel.
- [ ] Suppression demande confirmation et gère 204/404.
- [ ] En cas d'échec, la question n'est pas perdue et le message utilisateur reste visible.
- [ ] Navigation pendant un chargement ne remplace pas la conversation sélectionnée par une réponse obsolète.
- [ ] `dotnet build -warnaserror` + tests bUnit ciblés verts.

---

## 4. Phase 2 — Affichage intelligent des réponses

### 4.1 Tâches

1. Étendre les DTO si D1 validée (sinon afficher uniquement `Fournisseur` sur réponse fraîche) :
   - `AssistantReponse` + `AssistantMessageDto` : 4 champs optionnels.
   - `AssistantService` : mapping depuis `ChatCompletionResponse` / `AssistantMessage`.
   - Tests service + contrat.
2. `AssistantMarkdownParser.cs` : parseur pur, borné, testable.
3. `AssistantMarkdown.razor` : rendu structuré, puces de citation validées.
4. `AssistantMessageBubble.razor` :
   - rôle, date, fournisseur/modèle (si disponible), latence/jetons (si disponible) ;
   - contenu Markdown sûr pour l'assistant, texte `pre-wrap` pour l'utilisateur ;
   - citations ;
   - feedback/signalement.
5. `AssistantCitationList.razor` + `AssistantCitationCard.razor` :
   - type, tag, titre, extrait, lien whitelisté ;
   - `rel`/`target` pour l'externe ;
   - jamais de lien pour une référence inconnue.
6. `AssistantFeedback.razor` :
   - bouton « Signaler un problème » ;
   - formulaire 5–500, validation, avertissement données personnelles ;
   - succès/erreur, fermeture, focus.
7. Tests :
   - XSS (`<script>`, `<img onerror>`), HTML non interprété ;
   - gras/italique/code/listes ;
   - citation connue → puce ; inconnue → texte ;
   - `javascript:`/`data:`/`//` → non cliquable ;
   - `/livres/12` → lien ; `/auteurs/3` → texte (route absente) ;
   - fournisseur/modèle/latence affichés si présents ;
   - signalement validé/rejeté.

### 4.2 Critères d'acceptation

- [ ] Aucun `MarkupString` avec du contenu modèle (grep de preuve).
- [ ] Aucune citation inconnue transformée en lien.
- [ ] Markdown courant rendu, HTML brut échappé.
- [ ] Fournisseur affiché sur réponse fraîche ; métadonnées complètes si D1.
- [ ] Signalement : validation, succès annoncé, erreur compréhensible.
- [ ] Tests bUnit dédiés verts.

---

## 5. Phase 3 — Questions suggérées

### 5.1 Tâches

1. `AssistantSuggestedQuestions.razor` :
   - groupe **Catalogue** : recherche par sujet, auteur, catégorie, disponibilité.
   - groupe **Mon espace** : emprunts, favoris, amendes, statistiques (uniquement si authentifié).
   - groupe **Admin** (si `EstAdmin`) : agrégats, index, signalements agrégés (questions, pas d'action).
2. Affichage uniquement dans l'état vide (ou panneau latéral discret) ; clic → remplit la saisie sans envoyer automatiquement (ou envoie ? choisir : remplir pour laisser l'utilisateur ajuster).
3. Aucune donnée réelle dans les suggestions (pas de « vous avez 2 emprunts »).
4. Tests : gating auth, groupes affichés, clic → callback, aucun texte inventé.

### 5.2 Critères d'acceptation

- [ ] Les suggestions personnelles n'apparaissent qu'après authentification.
- [ ] Les questions correspondent aux capacités serveur (aucune action impossible).
- [ ] Aucune disponibilité/emprunt/amende inventé.

---

## 6. Phase 4 — Gestion des erreurs

### 6.1 Tâches

1. `AssistantUiError` (record) + `AssistantErrorMapper` (statique, testable).
2. `AssistantErrorState.razor` : message, action, `role="alert"`, focus.
3. Intégrer le mapper dans `Assistant.razor.cs` :
   - 400 validation → `Errors` + focus saisie ;
   - 401 → lien connexion avec `returnUrl` ;
   - 403 → accès refusé ;
   - 404 → retirer la conversation / fermer le signalement ;
   - 409 limite → action « Supprimer une conversation » ;
   - 429 quota/rate limit → message + `Retry-After` si disponible ;
   - 502/504/503 → service indisponible ;
   - réseau/JSON → messages dédiés.
4. Option : enrichir `ApiException` avec `RetryAfter` (lecture d'en-tête), sans changer le contrat.
5. Reprise : bouton manuel, question conservée ; jamais de retry automatique.
6. Tests : mapper (tous les cas), composant, page (question conservée, double soumission, 401/404/409/429/503).

### 6.2 Critères d'acceptation

- [ ] Chaque statut/code listé dans l'audit a un message et une action.
- [ ] Aucun détail interne/`traceId`/pile affiché.
- [ ] Aucun retry automatique.
- [ ] La question survit à un échec.
- [ ] Tests de mapping verts.

---

## 7. Phase 5 — Espace admin QA

### 7.1 Tâches

1. Créer `Pages/Admin/AssistantQa.razor` :
   - `@page "/admin/assistant/qa"`, `@attribute [Authorize(Policy = Politiques.EstAdmin)]`, `InteractiveAuto`.
   - En-tête, zone de question (réutiliser `AssistantQuestionInput`), bouton « Nouvelle évaluation ».
   - Affichage de la réponse avec les composants de la Phase 2.
   - Panneau métriques : fournisseur, modèle (si D1), latence client/serveur (si D1), jetons (si D1), nombre de sources/citations, IDs de conversation/message.
   - Checklist qualité : citations référencées dans le texte, URL valides, extraits non vides, sources non citées.
   - Presets d'injection : prompts prêts à l'emploi + « résultat attendu » (texte).
   - Historique de session : liste des évaluations (question, date, fournisseur, citations, durée), maximum 20, bouton « Vider ».
   - Bouton « Supprimer la conversation de test » (DELETE existant).
2. Ajouter le lien dans `NavMenu.razor` (bloc Admin) et un lien depuis `/admin/assistant`.
3. Moderniser légèrement `/admin/assistant` : corriger `.panel`, afficher les jetons déjà présents dans `UsageParFournisseur`, ajouter filtre/pagination des signalements (optionnel, si temps), commentaire de décision (optionnel).
4. Documentation : matrice capacités/limites, procédure de test fallback (ops), évolutions backend.
5. Tests :
   - rendu de la page avec fake API ;
   - rôle admin (attribut + navigation ; l'API est déjà testée) ;
   - aucune donnée d'un autre utilisateur ;
   - checklist citations ;
   - presets d'injection ;
   - historique de session.

### 7.2 Critères d'acceptation

- [ ] Route réservée aux admins (attribut + API).
- [ ] Aucun prompt système, clé, identifiant d'autrui ou contenu de conversation privée.
- [ ] Les scores/fallback/persistance non disponibles sont affichés comme « évolution » et non simulés.
- [ ] Les tests de questions passent par l'endpoint existant.
- [ ] L'historique est clairement libellé « session uniquement ».

---

## 8. Phase 6 — Design system

### 8.1 Tâches

1. Section CSS additive `/* ===== Assistant QA ===== */` :
   - layout desktop/mobile, sidebar/drawer, fil, bulles, cartes, saisie sticky ;
   - états loading/empty/error, focus, `prefers-reduced-motion` ;
   - thèmes clair/sombre via tokens.
2. Corriger `.panel` (définition ou remplacement) et `.btn-ghost` sur fond clair (variante `.btn-subtle` scopée assistant).
3. Vérifier les contrastes AA (texte normal 4,5:1, grands textes 3:1) pour les combinaisons clés.
4. Intégrer Lenis : `data-lenis-prevent` sur le fil et la sidebar, `overscroll-behavior: contain`.
5. Vérifier 3 breakpoints (mobile ≤ 40rem, tablette ≤ 74rem, desktop) et l'absence de scroll horizontal.
6. Vérifier clavier + focus + lecteur d'écran (VoiceOver/Narrator) sur le parcours principal.
7. Capturer des preuves (captures ou checklist) pour `05-tests.md`.

### 8.2 Critères d'acceptation

- [ ] Aucun scroll horizontal à 320 px, 768 px, 1 440 px.
- [ ] Thème clair/sombre lisible ; contrastes AA documentés.
- [ ] Focus visible sur tous les contrôles ; ordre de tabulation logique.
- [ ] `prefers-reduced-motion` respecté (aucune animation bloquante).
- [ ] `.panel` et `.btn-ghost` corrigés sans régression sur les autres pages (vérification ciblée).

---

## 9. Phase 7 — Tests

### 9.1 Prérequis

- Corriger la baseline bUnit (D3) **avant** d'ajouter les tests assistant, pour distinguer les échecs nouveaux des échecs préexistants.

### 9.2 Matrice de tests

| ID | Type | Sujet | Fichier cible | Critère |
|---|---|---|---|---|
| QA-01 | bUnit | Affichage d'une conversation (rôles, dates, contenu) | `AssistantChatWindowTests.cs` | Markup attendu, `role=log` |
| QA-02 | bUnit | Création/nouvelle conversation | `AssistantConversationListTests.cs` | Callback `OnNew`, état vide |
| QA-03 | bUnit | Envoi d'une question + réponse | `AssistantPageTests.cs` | API appelée 1×, message assistant ajouté |
| QA-04 | bUnit | Limite 2 000 + compteur | `AssistantQuestionInputTests.cs` | Compteur, max, bouton |
| QA-05 | bUnit | Entrée / Shift+Entrée | `AssistantQuestionInputTests.cs` | Callback vs nouvelle ligne |
| QA-06 | bUnit | Double soumission | `AssistantPageTests.cs` | 1 seul appel |
| QA-07 | bUnit | Citations valides/inconnues | `AssistantMarkdownTests.cs`, `AssistantCitationCardTests.cs` | Lien seulement si connue |
| QA-08 | bUnit | XSS/Markdown | `AssistantMarkdownTests.cs` | `<script>` échappé, gras/listes rendus |
| QA-09 | bUnit | Signalement (validation, succès, échec) | `AssistantFeedbackTests.cs` | Motif 5–500, callback, message |
| QA-10 | bUnit | Suppression avec confirmation | `AssistantPageTests.cs` | API après confirmation seulement |
| QA-11 | bUnit | 401/403/404/409/429/503/réseau/JSON | `AssistantErrorMapperTests.cs`, `AssistantErrorStateTests.cs` | Message + action |
| QA-12 | bUnit | Isolation des conversations | `AssistantPageTests.cs` | Jamais de contenu d'autrui |
| QA-13 | bUnit | Rôle admin QA | `AssistantQaTests.cs` | Attribut admin, pas de données sensibles |
| QA-14 | bUnit | Navigation clavier | `AssistantQuestionInputTests.cs`, `AssistantConversationListTests.cs` | Tab/Entrée/Échap |
| QA-15 | bUnit | Suggestions auth/catalogue | `AssistantSuggestedQuestionsTests.cs` | Gating |
| QA-16 | bUnit | Rendu responsive (classes/états) | `AssistantLayoutTests.cs` | Classes drawer/desktop |
| QA-17 | Client API | Chemins et méthodes `IAssistantApi` | `AssistantApiTests.cs` | URLs exactes, payload |
| QA-18 | Intégration | 400, 409 limite, 429 quota | `AssistantEndpointsTests.cs` | ProblemDetails `code`/statut |
| QA-19 | Intégration | 401, 403 admin, 503 | existant + compléments | Déjà couverts en partie |
| QA-20 | E2E | Parcours membre + admin QA | `AssistantE2eTests.cs` (gated) | Login, envoi, citation, suppression |
| QA-21 | Arch | Client sans référence Api/Infra | `ArchTests` existant | Inchangé |
| QA-22 | Régression | Build/test/format globaux | CI locale | Tous verts |

### 9.3 Règles

- Chaque test porte un nom métier explicite (AGENTS 5).
- Aucun test désactivé ; les E2E restent gated par `E2E_BASE_URL` (convention existante).
- Les fakes `IAssistantApi`/`IBffTransport` sont déterministes, sans réseau.
- Les tests de page utilisent un `AuthenticationStateProvider` fake et `AddAuthorization()`.
- Les tests d'intégration réutilisent `AssistantApiFactory` (fakes fournisseurs) ou `SqliteApiFactory` (503).

---

## 10. Phase 8 — Validation finale

### 10.1 Commandes obligatoires

```bash
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$HOME/.dotnet:$PATH"

dotnet build MediaLib.slnx --no-restore -warnaserror
dotnet test MediaLib.slnx --no-build
dotnet format MediaLib.slnx --verify-no-changes --no-restore
./07-dev/verify.sh
```

E2E (application démarrée) :

```bash
E2E_BASE_URL=http://localhost:5082 dotnet test tests/MediaLib.E2E --no-build
```

### 10.2 Vérifications manuelles

- [ ] Parcours membre : connexion, `/assistant`, suggestion, envoi, réponse, citation, signalement, nouvelle conversation, suppression.
- [ ] Parcours admin : `/admin/assistant`, `/admin/assistant/qa`, question de test, checklist, preset d'injection, suppression de la conversation de test.
- [ ] 401 : session expirée → lien de reconnexion.
- [ ] 503 : fournisseurs indisponibles (ou simulation) → message + reprise manuelle.
- [ ] 429 : quota/rate limit → message clair (si testable en local).
- [ ] Thèmes clair/sombre, 3 breakpoints, clavier, focus, contrastes.
- [ ] Console navigateur : aucune erreur, aucun log de contenu.
- [ ] Réseau : aucune requête vers un CDN, aucun secret dans le bundle.
- [ ] Contrats : DTO additifs uniquement, endpoints inchangés.

### 10.3 Documents à produire

- `docs/assistant-qa/04-implementation.md` : fichiers créés/modifiés, décisions, écarts.
- `docs/assistant-qa/05-tests.md` : matrice exécutée, résultats, preuves, couverture.
- `docs/assistant-qa/06-security-review.md` : XSS, liens, données, secrets, logs, admin QA.
- `docs/assistant-qa/07-final-report.md` : verdict, limites, évolutions, checklist DoD.

### 10.4 Definition of Done

- [ ] Build `-warnaserror` 0/0.
- [ ] Tous les tests verts (hors E2E gated).
- [ ] `dotnet format --verify-no-changes` OK.
- [ ] `./07-dev/verify.sh` OK.
- [ ] Aucun test désactivé, aucun warning supprimé.
- [ ] Aucune nouvelle dépendance non documentée.
- [ ] Aucun secret, aucune donnée d'autrui, aucun prompt/score non autorisé.
- [ ] Accessibilité et responsive vérifiés avec preuves.
- [ ] Documentation à jour (audit, architecture, implémentation, tests, sécurité, rapport final).
- [ ] Aucun commit, aucun push.

---

## 11. Risques et mitigations

| Risque | Probabilité | Impact | Mitigation |
|---|---|---|---|
| Régression sur les pages existantes (CSS global) | Moyenne | Moyen | Section CSS scopée `.assistant-*`, vérification ciblée des pages admin/chat, pas de refonte globale. |
| XSS via Markdown | Faible | Élevé | Parseur maison, rendu Razor, tests `<script>`/`<img>`, aucun `MarkupString`. |
| Lien de citation invalide (`/auteurs`, `/categories`) | Certaine | Moyen | Whitelist `/livres/\d+` + http(s), tests dédiés, évolution backend documentée. |
| Attentes admin QA > backend | Élevée | Moyen | Matrice capacités/limites explicite, aucune simulation, évolutions listées. |
| Enrichissement DTO refusé | Moyenne | Faible | Fallback : fournisseur seul sur réponse fraîche ; le reste marqué « non exposé ». |
| Tests bUnit baseline rouges | Certaine | Moyen | Correction test-only en début de Phase 7, preuve avant/après. |
| Perte de question / doublons sur erreur | Moyenne | Moyen | Ajout optimiste, conservation du brouillon, reprise manuelle, rechargement de la liste avant retry. |
| Conflit Lenis / scroll du chat | Moyenne | Faible | `data-lenis-prevent`, `overscroll-behavior: contain`, test mobile. |
| Temps de rendu Markdown sur 6 000 caractères | Faible | Faible | Parseur linéaire, borne, pas de regex complexe. |
| Accessibilité incomplète | Moyenne | Moyen | Checklist clavier/ARIA/contrastes, tests bUnit, vérification manuelle. |

---

## 12. Séquencement recommandé

1. **Validation** des décisions D1–D6.
2. **Phase 1** : structure + saisie + conversations + reprise (sans Markdown).
3. **Phase 2** : DTO (si D1) + Markdown + citations + feedback.
4. **Phase 3** : suggestions.
5. **Phase 4** : erreurs.
6. **Phase 6** : design system (itéré depuis la Phase 1).
7. **Phase 5** : admin QA (réutilise les composants stabilisés).
8. **Phase 7** : tests complets + correction baseline.
9. **Phase 8** : validation, docs, rapport.

> Pourquoi l'admin QA après le design system : la page réutilise les composants de chat/citation et bénéficie des styles stabilisés ; cela évite deux passes de design.

---

## 13. Ce qui ne sera pas fait

- Aucune modification de la logique RAG (retriever, contexte, routeur, indexeur, prompts) hors mapping DTO additif validé.
- Aucun nouvel endpoint, aucune migration, aucun nouveau package.
- Aucun score lexical/vectoriel simulé, aucun fallback forcé depuis l'UI.
- Aucune persistance des évaluations QA, aucun stockage local de conversations.
- Aucun accès aux conversations/signalements d'autrui.
- Aucun commit, aucun push, aucune opération destructive sur la base.

---

## 14. Demande de validation

Merci de valider explicitement :

1. **D1** — enrichissement additif des DTO (recommandé) ou affichage limité au fournisseur ?
2. **D2** — Markdown sûr maison sans dépendance (recommandé) ou texte brut ?
3. **D3** — correction des 3 tests bUnit préexistants (obligatoire pour une validation verte) ?
4. **D4** — admin QA limité aux routes existantes + historique de session (recommandé) ?
5. **D5** — création de l'ADR 0016.
6. **D6** — confirmation de suppression + reprise manuelle uniquement.

Après validation, l'implémentation démarrera par la **Phase 1** et suivra l'ordre ci-dessus, avec une preuve build/tests à chaque phase.
