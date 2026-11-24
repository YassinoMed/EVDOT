# Structure cible du dépôt
```
MediaLib/
├─ AGENTS.md
├─ global.json  Directory.Build.props  Directory.Packages.props  .editorconfig
├─ MediaLib.sln (ou .slnx)
├─ docs/                              # ce dossier
├─ src/
│  ├─ MediaLib.Domain/                # entités, value objects, invariants, erreurs
│  ├─ MediaLib.Application/           # services, ports (IClock, IRefreshTokenStore…), Result<T>
│  ├─ MediaLib.Infrastructure/        # EF Core, Identity, migrations, seed, JWT, hachage
│  ├─ MediaLib.Shared/                # DTO, constantes Roles/Politiques, PagedResult
│  ├─ MediaLib.Api/                   # Features/*, composition root, OpenAPI, rate limiting
│  ├─ MediaLib.Web/                   # hôte Blazor + BFF
│  └─ MediaLib.Web.Client/            # composants WASM/Auto
└─ tests/
   ├─ MediaLib.Domain.Tests/
   ├─ MediaLib.Application.Tests/
   ├─ MediaLib.Api.IntegrationTests/  # WebApplicationFactory + Testcontainers
   ├─ MediaLib.ArchTests/
   ├─ MediaLib.Web.Tests/             # bUnit
   └─ MediaLib.E2E/                   # Playwright
```
Note énoncé : exigences minimales = Api, Shared, Web. Les autres projets sont des ajouts justifiés par ADR 0001.
