# Blazor Root Cause — Phase 1 (stratégie de correction)

**Date :** 2026-12-13 · À partir de `blazor-audit.md`. Aucun correctif « cosmétique » : SRI reste **activé**.

## 1. Causes confirmées et priorité

| # | Cause (confirmée par preuve) | Effet sur les erreurs signalées | Priorité | Correctif |
|---|---|---|---|---|
| C1 | **Serveur démarré sur un build périmé** : le processus sert l'instantané du manifeste Static Web Assets de son démarrage ; tout rebuild ultérieur change les ~230 empreintes `_framework` (preuve : 404 sur `_framework/MediaLib.Web.Client.lygjgaxr08.wasm` **présent sur disque** ; serveur 5082 apparu/disparu pendant l'audit) | « Failed to fetch *.*.wasm / *.pdb », « mono_download_assets failures », SRI mismatch | **P0** | Procédure : stopper le serveur → rebuild → redémarrer → cache navigateur vidé (hard refresh). Standardiser le démarrage (C2) |
| C2 | **Aucun `launchSettings.json`** : URLs ad hoc (5082 observé vs 5091 par script), API 5080 souvent oubliée → BFF en échec, deux « sources de vérité » de ports | Confusion d'environnement, symptômes mélangés (WASM cassé + API injoignable) | **P1** | Ajouter `launchSettings.json` (Web `https://localhost:5082` + API `http://localhost:5080`) — fichiers **nouveaux**, rien d'écrasé |
| C3 | **Cache navigateur des ressources de boot** après changement d'empreintes (pas de service worker ; cache HTTP standard + caches Blazor) | « SRI's integrity checks failed » résiduels côté client | **P1** | Documenter hard-refresh / désactiver le cache pendant dev ; **aucune désactivation de SRI** |
| C4 | **Manifestes Debug/Release mélangés** (`obj` contient les deux TFM ; `verify.sh` build en Release, le dev tourne en Debug) | Risque de manifeste incohérent si le serveur est relancé sans rebuild propre | **P2** | Rebuild propre à chaque bascule de configuration (procédure) ; pas de suppression de fichiers |
| C5 | Compression `.gz` servie par Static Assets | **Non en cause** (en-têtes corrects via middleware) | — | Aucun changement |
| C6 | Versions de packages incompatibles | **Non en cause** (10.0.16 aligné partout, client+serveur) | — | Aucun changement |
| C7 | HTTPS/certificats, CSP, middleware | **Non en cause** | — | Aucun changement |

## 2. Causes écartées (avec preuve)

- **PWA/service worker** : aucun fichier → pas de cache SW.
- **CSP bloquante** : le hôte Web n'émet pas de CSP ; celle de l'API ne concerne pas le chargement WASM.
- **Incompatibilité de versions** : Client et Server sur le même CPM (10.0.16).
- **MIME types** : servables par le middleware Static Assets (vérifié en Phase 3 sur serveur sain).

## 3. Plan de correction (Phase 2)

1. **Nouveaux fichiers** `src/MediaLib.Web/Properties/launchSettings.json` (profil `https` : `https://localhost:5082`, http de secours) et `src/MediaLib.Api/Properties/launchSettings.json` (`http://localhost:5080`) — standardise les ports et aligne le BFF.
2. **Procédure opérationnelle** (script `launch-frontend.sh` inchangé, il est correct) : rebuild strict avant chaque démarrage ; un serveur = un build.
3. **Aucune modification** de csproj/Program.cs/manifestes — rien d'incohérent n'y a été trouvé.

## 4. Validation prévue (Phase 3)

1. `dotnet restore` + `dotnet build -warnaserror` (0/0 attendu).
2. Démarrage Web+API ; sondes curl : `/` 200, chaque ressource `_framework` du manifeste courant → 200 avec `Content-Type`/`Content-Length`/`Content-Encoding` corrects ; **zéro 404** sur les empreintes actuelles.
3. **Vérification SRI effective** : re-calcul SHA-256 (base64) du contenu servi vs attribut `integrity` de la page SSR.
4. Tests existants + **Playwright E2E** contre le serveur démarré (`E2E_BASE_URL`) : démarrage de l'app, navigation, connexion (preuve navigateur réel, incl. circuit interactif).
5. Aucune erreur 404/499/SRI attendue ; les échecs éventuels seront documentés, jamais masqués.
