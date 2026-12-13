# Blazor Audit — Phase 0 (lecture seule)

**Date :** 2026-12-13 · **Cible :** erreurs « Failed to fetch MediaLib.Web.Client.*.pdb / *.wasm », « SRI's integrity checks failed », « mono_download_assets failures » · **Aucun fichier modifié** (hors ces rapports).

## 1. Framework et version

| Élément | Valeur (preuve) |
|---|---|
| SDK .NET | **10.0.404** (`global.json`, `rollForward: latestFeature`) ; disponible via `~/.dotnet/dotnet` (le `dotnet` système n'a que 6/7) |
| Packages Blazor | `Microsoft.AspNetCore.Components.WebAssembly(.Server)` **10.0.16**, `Components.Authorization` 10.0.16 (CPM, `Directory.Packages.props`) — passés de 10.0.15 à 10.0.16 le 12 déc. (ADR 0015) |

## 2. Mode d'hébergement

**Blazor Web App, rendu `InteractiveAuto`** :
- `src/MediaLib.Web` (hôte serveur, SDK Web) : `AddInteractiveServerComponents()` + `AddInteractiveWebAssemblyComponents()`, référence `Components.WebAssembly.Server` ; sert le runtime WASM du client via **`MapStaticAssets()`** (`Web/Program.cs:102-109`).
- `src/MediaLib.Web.Client` (SDK `BlazorWebAssembly`) : composants interactifs, pages `@rendermode InteractiveAuto`.
- Pas de service worker ni PWA (recherche `*serviceworker*`, `*.webmanifest` : aucun fichier). Pas de `blazor.boot.json` sur disque : en .NET 10, la configuration de boot et l'intégrité (SRI) sont servies via le **manifeste Static Web Assets** (`obj/<TFM>/staticwebassets.build.endpoints.json`, 1353 endpoints dont **1299 `_framework`**).

## 3. Ressources WASM générées (constat clé)

`src/MediaLib.Web.Client/bin/Debug/net10.0/wwwroot/_framework/` : chaque assembly est émise en **fichier fingerprinté** :

- `MediaLib.Web.Client.lygjgaxr08.wasm` (+ `.gz`), `MediaLib.Web.Client.rwsg2zoeeo.pdb` (+ `.gz`)
- `MediaLib.Shared.f9clhlfjos.wasm`, `mscorlib.ufp82kajh9.wasm`, `System.Private.CoreLib.awh1m45xga.wasm`, … (~230 fichiers + variantes `.gz`)
- runtime : `dotnet.native.brtyf2p7t5.wasm`, `dotnet.native.bbiwzaak48.js`, `dotnet.runtime.l54crp4aof.js`, `icudt_*.dat`

**Tout rebuild change les empreintes** (hash dérivé du contenu). Les erreurs signalées (« Failed to fetch MediaLib.Web.Client.***.wasm/.pdb ») correspondent exactement à ce motif de nommage.

## 4. Reproduction en direct (curl, lecture seule)

| Sonde | Résultat |
|---|---|
| `GET https://localhost:5082/` | **HTTP 200** (14 297 o, `text/html`) au début de l'audit ; puis **connexion refusée** quelques minutes plus tard (`lsof :5082` vide, aucun processus `dotnet run`) |
| `GET /_framework/blazor.boot.json` | **404** (attendu en .NET 10 — manifeste servi dynamiquement) |
| `GET /_framework/MediaLib.Web.Client.lygjgaxr08.wasm` (fichier **présent sur disque**) | **404** — le serveur en cours d'exécution servait un **instantané de manifeste antérieur au dernier rebuild** |
| Ports 5091 / 5080 | injoignables (API BFF par défaut `http://localhost:5080` — `BffOptions.ApiBaseUrl` — non démarrée) |

Le serveur sur 5082 est démarré/arrêté de façon récurrente par le travail parallèle (aucun `launchSettings.json` : URLs ad hoc via `--urls`).

## 5. Configurations auditées

- `Program.cs` (Web) : ordre correct (`UseWebAssemblyDebugging` en dev, HSTS+`/Error` hors dev, `UseStaticFiles`, authN/authZ, antiforgery, `MapStaticAssets`, `MapBffEndpoints`, `MapRazorComponents` + modes interactifs). **Pas de CSP côté hôte Web** (la CSP `default-src 'none'` n'existe que sur l'API — sans effet sur le chargement WASM).
- `MediaLib.Web.csproj` / `MediaLib.Web.Client.csproj` : propres, versions alignées sur le CPM 10.0.16 (le `VersionOverride 10.0.15` obsolète a été retiré).
- `launchSettings.json` : **absent** dans les 3 projets → démarrage par `launch-frontend.sh` (Web `https://localhost:5091`, API `http://localhost:5080`) ou commandes ad hoc (5082 observé).
- `appsettings.json` : aucun côté Web (défauts code : `Bff:ApiBaseUrl = http://localhost:5080`) ; l'API exige `Jwt:Key` via User Secrets/env.
- Compression : fichiers précompressés **`.gz` uniquement** (pas de `.br`) servis par le middleware Static Assets avec en-têtes corrects — rien à corriger côté code.
- Service workers / PWA : aucun.
- HTTPS : certificat de dev (`curl -k` nécessaire) ; l'antiforgery exige HTTPS (`Cookie.SecurePolicy=Always`) — documenté dans `launch-frontend.sh`.

## 6. Cause de l'incohérence SRI (mécanisme exact)

1. Le navigateur reçoit du serveur la page + le manifeste de boot/intégrité **de l'instant du démarrage du serveur** (empreintes du build N).
2. Un rebuild (n'importe lequel : bump de packages 10.0.15→10.0.16, build stricts répétés, travail parallèle) régénère **toutes** les empreintes (build N+1) et remplace les fichiers sur disque.
3. Le serveur (toujours démarré sur le build N) répond 404 pour `*.wasm/.pdb` du build N (requêtes du navigateur) → « **Failed to fetch** » → « **mono_download_assets failures** » (échec de téléchargement des modules natifs/runtime par `dotnet.js`).
4. Quand le fichier demandé existe encore mais que le hash d'intégrité annoncé au navigateur (cache HTTP du navigateur ou manifeste périmé) ne correspond plus aux octets servis → « **SRI's integrity checks failed** ».
5. Un simple refresh ne suffit pas quand **le serveur** est le côté périmé ; il faut redémarrer le serveur après rebuild (+ vidage cache navigateur au besoin).

Aucune incohérence de configuration code n'a été trouvée : csproj, versions de packages, `MapStaticAssets`, compression, HTTPS et scripts (`App.razor` : gsap/lenis/motion + `blazor.web.js`) sont cohérents.
