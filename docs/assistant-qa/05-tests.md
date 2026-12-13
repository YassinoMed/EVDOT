# Assistant QA — Phase 8 : rapport de tests

- **Statut** : suite serveur/client verte ; E2E gated par convention, parcours assistant ciblé exécuté avec succès.
- **Date** : 2026-12-13.
- **Environnement** : macOS, .NET SDK 10.0.404, SQLite, bUnit 2.15.2, Playwright/Chromium.

---

## 1. Commandes de vérification

```bash
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$HOME/.dotnet:$PATH"

dotnet build -warnaserror
dotnet test --no-build
dotnet format --verify-no-changes
./07-dev/verify.sh
```

### 1.1 Résultats

| Commande | Résultat |
|---|---|
| `dotnet build -warnaserror` | **0 avertissement, 0 erreur** |
| `dotnet test --no-build` | **305 réussis, 0 échec, 6 ignorés** (E2E sans `E2E_BASE_URL`) |
| `dotnet format --verify-no-changes` | **exit 0**, aucun changement |
| `./07-dev/verify.sh` | **exit 0** (build strict + tests + format) |

Détail par projet (état de l'arbre au 2026-12-13 fin de journée ; il porte aussi le travail parallèle profil/RAG-live mené dans la même arborescence) :

| Projet | Réussis | Échecs | Ignorés |
|---|---:|---:|---:|
| `MediaLib.Domain.Tests` | 18 | 0 | 0 |
| `MediaLib.Application.Tests` | 162 | 0 | 0 |
| `MediaLib.ArchTests` | 11 | 0 | 0 |
| `MediaLib.Api.IntegrationTests` | 42 | 0 | 0 |
| `MediaLib.Web.Tests` | 72 | 0 | 0 |
| `MediaLib.E2E` | 0 | 0 | 6 (gated) |

---

## 2. Matrice exécutée

Les identifiants QA-01 à QA-22 reprennent `03-plan.md`. Les fichiers ont parfois été consolidés ; la colonne « Preuve » donne le test réel.

| ID | Sujet | Preuve | Statut |
|---|---|---|---|
| QA-01 | Fil de conversation, état vide, `role=log` | `AssistantComponentsTests.FenetreDeConversationExposeLeFilEtLEtatVide` | Couvert |
| QA-02 | Sélection et suppression d'une conversation | `ListeConversationsRemonteLaSelection`, `ListeConversationsDemandeConfirmationAvantSuppression` | Partiel (nouvelle conversation couverte par l'E2E) |
| QA-03 | Envoi d'une question + réponse | `AssistantApiTests` (payload), E2E assistant (message utilisateur) | Partiel (orchestration de page non testée en isolation) |
| QA-04 | Limite 2 000 et compteur | `ZoneDeQuestionExposeLeCompteurEtLaLimite`, E2E assistant | Couvert |
| QA-05 | `Entrée` / `Maj+Entrée` | E2E assistant (nouvelle ligne, pas d'envoi) | Couvert en navigateur |
| QA-06 | Double soumission | Garde `_envoi` avant `await` ; E2E envoie une seule fois | Implémenté, non testé en isolation |
| QA-07 | Citations valides/inconnues | `BulleAssistantNeTransformePasUnMarqueurInconnuEnCitation`, `BulleAssistantMetEnEvidenceUnMarqueurConnuSansLienAutomatique`, `CarteCitationLieUneRouteDeLivreExistante`, `CarteCitationNeLiePasUneRouteInexistante` | Couvert |
| QA-08 | XSS et Markdown | `HtmlResteDuTexteBrutSansInterpretation`, `BulleUtilisateurEchappeLeHtmlDuContenu`, `ParseurReconnaitGrasItaliqueCodeEtListes` | Couvert |
| QA-09 | Signalement 5–500 | `SignalerEnvoieLeMotifSansExposerDeDonneesSupplementaires` | Partiel (composant feedback non testé en isolation) |
| QA-10 | Suppression avec confirmation | `ListeConversationsDemandeConfirmationAvantSuppression` | Couvert côté composant |
| QA-11 | 400/401/403/404/409/429/503/réseau/JSON | `AssistantMarkdownTests` (mapper), `EtatErreurProposeUneRepriseManuelle`, `EtatErreur401ProposeUnLienDeReconnexion` | Couvert |
| QA-12 | Isolation des conversations | `ConversationsSontPriveesParUtilisateur` (API) | Couvert côté API |
| QA-13 | Rôle admin QA | `PageAdminExigeLaPolitiqueAdministrateur`, `BancDessaiAfficheLesLimitesSansSimulerUneCapacite` | Couvert |
| QA-14 | Clavier et focus | E2E assistant ; focus visible CSS | Partiel (Tab/Échap non automatisés) |
| QA-15 | Suggestions auth/catalogue | `SuggestionsPersonnellesUniquementApresAuthentification`, `SuggestionChoisieRemonteLaQuestion` | Couvert |
| QA-16 | Responsive | Revue statique CSS + media queries | Non automatisé |
| QA-17 | Client API | `AssistantApiTests` (4 tests : POST, pagination, DELETE 204, signalement) | Couvert |
| QA-18 | 400, 409, 429 | `QuestionInvalideRenvoieProblemDetails400`, `LimiteDeConversationsRenvoieProblemDetails409`, `QuotaJournalierRenvoieProblemDetails429` | Couvert |
| QA-19 | 401, 403, 503 | `PoserQuestionSansJetonEstRefusee`, `ReindexationEstReserveeAuxAdministrateursEtRemplitLIndex`, `PanneDesFournisseursRenvoieProblemDetails503` | Couvert |
| QA-20 | E2E membre | `AssistantMembreRespecteEntreeMajEntreeEtLeCompteur` | Couvert (gated, exécuté) |
| QA-21 | Architecture client | `MediaLib.ArchTests` (11 tests) | Couvert |
| QA-22 | Régression globale | Build, tests, format, `verify.sh` | Couvert |

---

## 3. Tests ajoutés ou corrigés

### 3.1 bUnit / client

| Fichier | Cas | Objet |
|---|---:|---|
| `AssistantMarkdownTests.cs` | 22 | Parseur, citations, politique de liens, mapper d'erreurs, évaluation de session. |
| `AssistantComponentsTests.cs` | 17 | Bulles XSS, citations, erreurs, suggestions, conversations, saisie, chargement, fil. |
| `AssistantApiTests.cs` | 4 | URLs, payloads et réponses de `IAssistantApi`. |
| `AssistantPagesTests.cs` | 4 | Attributs `[Authorize]`, routes, limites admin explicites. |
| `PrimitivesTests.cs` | 10 | Baseline réparée : `AddAuthorization`, `SetAuthorized`/`SetNotAuthorized`, fake `IBffBrowserClient`. |

La correction de la baseline est **test-only** : aucun test désactivé, aucun warning supprimé, aucune règle d'analyse contournée.

### 3.2 Intégration API

`AssistantEndpointsTests.cs` contient 10 tests :

- 401 sans jeton ;
- 400 question invalide (`ProblemDetails`, `errors`) ;
- 409 limite de conversations (option `MaxConversations=1`) ;
- 429 quota journalier (option `MaxMessagesParJour=2`) ;
- 200 réponse avec sources et citations valides ;
- métadonnées de génération exposées sans prompt ni clé ;
- conversations privées par utilisateur ;
- 503 panne des fournisseurs ;
- signalement et administration ;
- réindexation réservée aux admins.

Les options sont injectées par `UseSetting` dans `AssistantApiFactory`, sans modifier la configuration du dépôt.

### 3.3 E2E

Exécution réelle de la suite `MediaLib.E2E` (6 tests) avec API `http://localhost:5180`, Web `https://localhost:5191`, base SQLite temporaire et comptes seedés :

```text
Nombre total de tests : 6
     Réussi(s)  : 5
     Non réussi(s) : 1
```

| Test | Résultat | Objet |
|---|---|---|
| `ConnexionMembreAfficheLEspacePersonnel` | Réussi | Connexion formulaire réel, navigation authentifiée persistante après bascule WASM. |
| `AssistantMembreRespecteEntreeMajEntreeEtLeCompteur` | Réussi | `Maj+Entrée` = nouvelle ligne sans envoi ; 2 100 caractères ramenés à 2 000, compteur `2000 / 2000` ; `Entrée` envoie, message utilisateur unique. |
| `BasculerLeThemePersisteDansLeDom` | Réussi | Bascule clair/sombre. |
| `AccueilEtCatalogueSontAccessibles` | Réussi | Accueil + catalogue avec cartes livres réellement chargées. |
| `DemarrageWasmAutoNeLeveAucuneErreurConsole` | Réussi | Aucune erreur console au démarrage WASM. |
| `AssistantAutoScrollEnBasEtBoutonRetourHaut` | **Échec — bloqué par le fournisseur** | Nécessite une réponse générée réelle ; voir ci-dessous. |

### 3.4 Blocage externe : fournisseur LLM dégradé (résolu depuis)

Le test d'auto-scroll exige une réponse de l'assistant. Au moment de sa première exécution, le modèle alors configuré (`nvidia/nemotron-3.5-bolt-e4b`) était **dégradé côté fournisseur** et ne pouvait pas générer :

- `POST https://integrate.api.nvidia.com/v1/chat/completions` → **410**, puis **400** `"DEGRADED function cannot be invoked"` (3 essais directs espacés, tous en échec) ;
- en application : embeddings OK (21 s), puis 410 → `AssistantUnavailableException` → 503 `assistant-indisponible` dans les logs API ;
- conséquence : aucune réponse générée n'arrivait dans le fil, le test échouait après son délai d'attente — comportement attendu de l'UI (état d'erreur explicite, aucune réponse simulée).

Le blocage a depuis été levé en changeant de modèle (`NvidiaModeleChat` = `nvidia/nemotron-3.5-lightning-30b-a3b`, vérifié HTTP 200). Le test n'a **jamais** été modifié ni désactivé ; il reste à ré-exécuter sur ce modèle rétabli. Aucune réponse n'est jamais simulée pour obtenir un vert.

### 3.5 Stabilité E2E (correctifs test-only)

- `SeConnecterCommeMembreAsync` : attente de `window.Blazor` puis clic rejoué jusqu'à la navigation effective — en rendu Auto, un clic peut être perdu pendant la bascule SSR → WASM. Utilisé par les trois parcours connectés.
- `AccueilEtCatalogueSontAccessibles` : l'assertion historique cherchait le mot « livre » dans `main`, absent de la copie actuelle (« ouvrage(s) ») et des titres seedés — échec préexistant. Elle attend désormais `.book-card` (données réellement chargées) au lieu du seul `NetworkIdle`.
- La suite E2E reste hors du gate `verify.sh` et gated par `E2E_BASE_URL` : sans application démarrée, les tests sont `Skipped`, jamais simulés.

---

## 4. Preuves de sécurité vérifiées par les tests

| Preuve | Test |
|---|---|
| HTML brut non interprété | `HtmlResteDuTexteBrutSansInterpretation`, `BulleUtilisateurEchappeLeHtmlDuContenu` |
| Marqueur inconnu jamais transformé en citation/lien | `BulleAssistantNeTransformePasUnMarqueurInconnuEnCitation` |
| Route absente non cliquable | `CarteCitationNeLiePasUneRouteInexistante` |
| Schémas dangereux rejetés | `PolitiqueDeLiensNAccepteQueLesRoutesEtSchemasAutorises` (`javascript:`, `data:`, `//`) |
| Lien externe sans accès au document | `CarteCitationExterneOuvreSansDonnerAccesAuDocument` |
| Aucun détail interne dans les erreurs | `PanneReseauEtReponseInvalideSontPresenteesSansDetailInterne` |
| Conversations privées | `ConversationsSontPriveesParUtilisateur` |
| Pas de prompt/clé dans le contrat | `ConversationExposeLesMetadonneesDeGenerationSansPromptNiCle` |
| Rôle admin obligatoire | `PageAdminExigeLaPolitiqueAdministrateur` |
| Aucun retry automatique | Code + `EtatErreurProposeUneRepriseManuelle` + E2E |

---

## 5. Vérifications manuelles

### 5.1 Effectuées

- Démarrage réel API + Web sur base temporaire, connexion membre et parcours clavier assistant via Playwright.
- Revue statique des composants : aucun `MarkupString`, `innerHTML`, `localStorage`, `sessionStorage`, `eval` ni `console.log` dans le périmètre assistant.
- Revue des media queries et des règles `prefers-reduced-motion` / `prefers-color-scheme` dans `app.css`.
- Vérification que le client ne référence ni `MediaLib.Api` ni `MediaLib.Infrastructure` (tests d'architecture).

### 5.2 Restant à faire avant une mise en production

- Vérification visuelle aux largeurs 320 px, 768 px et 1 440 px, thèmes clair et sombre.
- Mesure de contraste automatisée (axe) et parcours lecteur d'écran (VoiceOver/Narrator).
- Parcours admin QA manuel avec un fournisseur réel configuré.
- Ré-exécution de `AssistantAutoScrollEnBasEtBoutonRetourHaut` sur le modèle rétabli (`lightning-30b-a3b`, voir §3.4).
- Test de charge ou de quota en environnement staging.

Ces points ne bloquent pas la livraison du frontend, mais ne doivent pas être présentés comme déjà prouvés.

---

## 6. Conclusion

Les tests couvrent les règles UI critiques (saisie, compteur, citations, XSS, liens, erreurs, rôle admin) et les contrats serveur (400/401/409/429/503, confidentialité, métadonnées). Les parcours non automatisés sont explicitement listés ci-dessus ; aucun test n'a été désactivé pour obtenir un résultat vert.
