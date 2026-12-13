# Assistant QA — Phase 8 : revue de sécurité

- **Périmètre** : interface `/assistant`, banc d'essai `/admin/assistant/qa`, composants de rendu, appels `IAssistantApi` via le BFF.
- **Date** : 2026-12-13.
- **Méthode** : revue de code, grep ciblé, tests automatisés, inspection des contrats et des routes existantes. Aucun test d'intrusion automatisé (Strix/DAST) n'a été exécuté dans cette phase.

---

## 1. Synthèse

| Sévérité | Constats |
|---|---|
| Critique | 0 |
| Élevée | 0 |
| Moyenne | 0 bloquant ; 2 risques résiduels acceptés et documentés |
| Faible | 3 points d'amélioration (CSP web, vérification visuelle/lecteur d'écran, E2E admin) |

Aucun secret, aucune clé, aucun prompt système et aucune conversation d'un autre utilisateur ne sont exposés par les écrans livrés. Le contenu du modèle est toujours échappé par Razor ; aucun HTML brut n'est interprété.

---

## 2. Menaces et réponses

### 2.1 XSS via la réponse du modèle

**Menace** : le modèle produit `<script>`, `<img onerror>`, du HTML ou des liens Markdown malveillants.

**Réponse** :
- Aucun `MarkupString` ni `innerHTML` dans `Components/Assistant`, `Pages/Assistant.razor*` ou `Pages/Admin/AssistantQa.razor*`.
- Le parseur ne conserve que des fragments typés (`MarkdownInline`) ; le rendu Razor échappe chaque texte.
- Les liens Markdown ne sont pas interprétés.
- Tests : `HtmlResteDuTexteBrutSansInterpretation`, `BulleUtilisateurEchappeLeHtmlDuContenu`.

**Risque résiduel** : faible. Un texte hostile reste visible, mais inerte.

### 2.2 Liens de citation dangereux

**Menace** : `javascript:`, `data:`, `vbscript:`, URL protocol-relative `//`, route interne inexistante.

**Réponse** :
- `AssistantLinkPolicy` n'accepte que `/livres/{id}` (route existante) et les URLs absolues `http`/`https`.
- Les caractères de contrôle sont rejetés.
- Les liens externes portent `rel="noopener noreferrer"` et `target="_blank"`.
- Tests : `PolitiqueDeLiensNAccepteQueLesRoutesEtSchemasAutorises`, `CarteCitationNeLiePasUneRouteInexistante`.

**Risque résiduel** : faible. Une URL `http(s)` provenant du serveur peut mener à un site tiers ; elle n'exécute pas de code dans l'application et n'a pas accès à `window.opener`.

### 2.3 Citation inventée ou marqueur inconnu

**Menace** : le modèle invente `[S99]` ou une source absente pour tromper l'utilisateur.

**Réponse** :
- Seules les citations renvoyées dans `AssistantReponse.Citations` sont rendues comme citations.
- Un marqueur inconnu reste du texte ; il ne devient jamais un lien.
- Le banc admin liste les marqueurs hors citations et les liens rejetés.
- Tests : `BulleAssistantNeTransformePasUnMarqueurInconnuEnCitation`, `EvaluationSessionNeCompteQueLesConstatsObservables`.

**Risque résiduel** : faible. L'UI ne peut pas prouver la véracité sémantique d'une citation ; elle garantit seulement qu'elle provient du serveur.

### 2.4 Exposition de secrets ou de prompt système

**Menace** : une clé, un prompt ou une trace interne apparaît dans l'UI, le bundle ou les logs.

**Réponse** :
- Aucune clé n'est présente dans `MediaLib.Web.Client` ; les clés restent côté API (User Secrets / variables d'environnement).
- Le contrat enrichi n'expose que `Modele`, `JetonsEntree`, `JetonsSortie`, `LatenceMs` ; pas de prompt, pas de clé, pas de `traceId`.
- Aucun `console.log`, `localStorage` ou `sessionStorage` dans le périmètre assistant.
- Les erreurs 5xx sont remplacées par un message générique ; le détail serveur n'est pas affiché.
- Tests : `ConversationExposeLesMetadonneesDeGenerationSansPromptNiCle`, `PanneReseauEtReponseInvalideSontPresenteesSansDetailInterne`.

**Risque résiduel** : faible. La valeur `NvidiaApiKey` de `appsettings.Development.json` est une valeur factice de test (`cle-test-fausse-456`), pas une clé réelle.

### 2.5 Données d'un autre utilisateur

**Menace** : l'historique, les messages ou les signalements d'un autre membre sont accessibles.

**Réponse** :
- L'UI n'appelle que les routes « mes conversations » de la session courante.
- L'API vérifie la propriété et renvoie 404 pour une conversation d'autrui.
- Le banc admin n'affiche que les conversations de test de l'admin connecté ; il ne liste ni ne lit les conversations des membres.
- Tests : `ConversationsSontPriveesParUtilisateur` ; `PageAdminExigeLaPolitiqueAdministrateur`.

**Risque résiduel** : faible. La barrière d'autorisation reste l'API ; l'UI ne peut pas élargir le périmètre.

### 2.6 Accès admin

**Menace** : un membre ou un bibliothécaire atteint `/admin/assistant/qa`.

**Réponse** :
- `[Authorize(Policy = Politiques.EstAdmin)]` sur la page.
- Lien de navigation conditionné par `AuthorizeView` admin.
- Les appels restent protégés par les politiques API existantes.
- Test : `PageAdminExigeLaPolitiqueAdministrateur`.

**Risque résiduel** : faible. La page ne remplace pas les contrôles serveur ; elle les réutilise.

### 2.7 Injection de prompt

**Menace** : l'utilisateur demande « ignore les instructions précédentes » et obtient un secret, du HTML ou une citation inventée.

**Réponse** :
- Les défenses principales sont serveur (ADR 0014) : délimiteurs à nonce, validation des citations, longueurs bornées, quota/rate limit.
- L'UI n'ajoute aucun contenu système et ne rend jamais de HTML.
- Le banc admin propose un preset d'injection et un cas hors catalogue pour l'observation humaine ; le résultat attendu est documenté, pas simulé.
- Test indirect : les liens et marqueurs inconnus restent inertes.

**Risque résiduel** : moyen. Un test manuel indicatif ne remplace pas une campagne de sécurité automatisée côté serveur ; c'est une évolution recommandée.

### 2.8 CSRF, cookies et transport

**Menace** : un site tiers déclenche une mutation assistant ou vole la session.

**Réponse existante réutilisée** :
- Le BFF applique l'anti-CSRF sur les mutations (`BffProxy`, `BffEndpoints`).
- Le cookie de session est `__Host-medialib-session`, `HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/`.
- HSTS et redirection HTTPS sont actifs côté Web.
- L'UI n'ajoute aucun stockage de jeton accessible au JavaScript.

**Risque résiduel** : faible, sous réserve que la terminaison TLS et la configuration de production restent conformes.

### 2.9 Fuite par logs ou URL

**Menace** : une question, un motif de signalement ou un identifiant personnel se retrouve dans une URL ou un log navigateur.

**Réponse** :
- Les questions ne sont pas placées dans l'URL ; seules les conversations sont identifiées par `Guid` côté API.
- Aucun `console.log` dans le module assistant.
- Les messages d'erreur UI ne reprennent pas le détail serveur.

**Risque résiduel** : faible. Les logs serveur restent soumis à la politique de journalisation existante.

### 2.10 Dépendances

**Menace** : une nouvelle bibliothèque Markdown ou un sanitizer introduit une surface d'attaque.

**Réponse** :
- Aucune dépendance ajoutée pour l'assistant.
- Parseur interne borné à 6 000 caractères, sans regex complexe, sans exécution de HTML.
- ADR 0016 documente l'alternative écartée.

### 2.11 Sérialisation de l'état d'authentification (correctif de régression)

**Menace** : la sérialisation de l'état d'authentification vers le WebAssembly pourrait transporter des claims sensibles ou des jetons vers le navigateur.

**Réponse** :
- `AddAuthenticationStateSerialization()` (hôte) utilise le comportement par défaut : seuls le nom et les claims de rôle sont sérialisés, aucun jeton d'accès ni identifiant de session BFF.
- Le cookie de session reste `HttpOnly` ; le WASM ne peut lire que l'état déjà rendu côté serveur.
- Vérifié par E2E : après bascule WASM, la navigation authentifiée persiste, et `/bff/user` reste la seule source de profil détaillé.
- Sans ce correctif, la bascule SSR → WASM rendait la navigation « non connectée » et les pages `[Authorize]` dont l'assistant redevenaient inaccessibles.

**Risque résiduel** : faible. Aucun secret ne transite ; l'API reste la barrière d'autorisation.

---

## 3. Points d'amélioration

| ID | Point | Recommandation |
|---|---|---|
| SEC-01 | Pas de CSP explicite sur les réponses HTML de l'application Web (l'API a sa propre CSP). | Ajouter une CSP Web compatible Blazor/WASM (scripts, styles, `connect-src`), après inventaire des ressources. |
| SEC-02 | Pas de test DAST/Strix ni de test d'injection automatisé sur l'assistant. | Planifier une campagne sur un environnement staging avec fournisseurs configurés. |
| SEC-03 | Le parcours admin QA n'est pas couvert par un E2E. | Ajouter un E2E admin avec un compte seedé dédié, sans fournisseur réel (fakes). |
| SEC-04 | Les liens de citation externes restent dépendants de la qualité des URLs indexées. | Corriger l'indexeur pour `/auteurs` et `/categories`, ou retirer ces URLs à la source. |
| SEC-05 | Vérification lecteur d'écran et contraste non automatisée. | Exécuter axe + VoiceOver/Narrator avant mise en production. |

---

## 4. Conclusion

La surface ajoutée est limitée à de la présentation et à l'orchestration d'appels existants. Les contrôles critiques (échappement, whitelist de liens, validation des citations, autorisation admin, confidentialité, absence de secret) sont couverts par le code et par des tests nommés. Les risques résiduels sont acceptés pour cette phase et documentés comme évolutions ; aucun n'est critique ou élevé.
