# Module Inventory — Phase 0

**Date:** 2026-12-12 · All facts verified from `*.csproj`, `MediaLib.slnx`, `Directory.Packages.props`.

## 1. Project dependency graph

```
MediaLib.Api            → Application, Infrastructure, Domain, Shared   (+ NuGet: JwtBearer, OpenApi, Scalar,
                                                                        Http.Resilience, Serilog*, OTel*, YARP*)
MediaLib.Infrastructure → Application, Domain                             (+ EF Core SqlServer/Sqlite/Design,
                                                                        Identity.EFCore, JwtBearer)
MediaLib.Application    → Domain, Shared                                   (no NuGet)
MediaLib.Web            → Shared, Web.Client                               (+ WASM.Server)
MediaLib.Web.Client     → Shared                                           (+ WASM, Components.Authorization)
MediaLib.Domain         → (none)
MediaLib.Shared         → (none)
```

(* = referenced but unused in code — see repository-audit.md §6.)

Direction matches Clean Architecture; it is **enforced by tests** (`tests/MediaLib.ArchTests/ArchitectureTests.cs`, 11 tests):
Domain ⊄ EF/AspNetCore · Application ⊄ EF Core · Shared has no internal deps and never exposes Domain entity types in public signatures · Web/Web.Client never reference Api/Infrastructure/Domain · Api.Features never touch `DbContext`.

## 2. Projects

| Project | Kind | Target | Direct NuGet (resolved) | Role |
|---|---|---|---|---|
| MediaLib.Domain | class lib | net10.0 | none | Entities, value objects (`Isbn`), `ErreurMetier`/`Resultat<T>`, business rules R1–R8+ |
| MediaLib.Shared | class lib | net10.0 | none | DTOs (`Dto/*`), `Roles`, `Politiques`, `PagedResult<T>` — the **only** contract the Blazor client may use |
| MediaLib.Application | class lib | net10.0 | none | `Services/*` (17 services), `Ports/*` (19 interfaces: repositories, IClock, ITokenService, IRefreshTokenStore, ITotpService, ITransactionManager, IUnitOfWork, IAuditWriter…), `ConcurrencyException` |
| MediaLib.Infrastructure | class lib | net10.0 | EF Core SqlServer 10.0.15, Sqlite 10.0.15, Design 10.0.15, Identity.EFCore 10.0.15, JwtBearer 10.0.15 | `AppDbContext : IdentityDbContext<AppUser>`, 12 EF repositories, 1 migration, JWT, hashing, TOTP, HIBP, cover/backup storage, seeder |
| MediaLib.Api | web | net10.0 | JwtBearer, OpenApi, Scalar, Http.Resilience, Serilog*, OTel (4), YARP* | Minimal-API vertical slices `Features/*` (16 groups), middleware, health checks, rate limiting |
| MediaLib.Web | web | net10.0 | WASM.Server | Blazor host + BFF (`Bff/*`, `Auth/*`), antiforgery, `/api/{**path}` proxy |
| MediaLib.Web.Client | Blazor WASM | net10.0 | WASM, Components.Authorization 10.0.15 | Razor pages/components, API client interfaces + BFF transports, auth state providers |

## 3. Test projects

| Project | Stack | Count (baseline) |
|---|---|---|
| MediaLib.Domain.Tests | xunit 2.9.3 + Shouldly | 13 passed |
| MediaLib.Application.Tests | xunit + Shouldly + hand-written `Fakes/` | 15 passed |
| MediaLib.ArchTests | xunit + NetArchTest 1.3.2 | 11 passed |
| MediaLib.Api.IntegrationTests | xunit + Mvc.Testing 10.0.15 + Testcontainers.MsSql 4.17.0 + Respawn 7.0.0 + Shouldly (`SqliteApiFactory`, SQLite bootstrap test) | 1 passed |
| MediaLib.Web.Tests | bUnit 2.15.2 + AngleSharp | 2 passed |
| MediaLib.E2E | Playwright 1.65.1, gated by `E2E_BASE_URL` | 3 skipped |

## 4. Central package management

`Directory.Packages.props` (CPM + transitive pinning): Microsoft.* / EF Core / Identity 10.0.15; HybridCache & Http.Resilience 10.11.1; Scalar 3.2.0; Serilog 10.0.0; OTel 1.21.0; YARP 2.3.0; Testcontainers.MsSql 4.17.0; xunit 2.9.3; Test SDK 18.12.0; Shouldly 4.3.0; bUnit 2.15.2; AngleSharp 1.10.1; Playwright 1.65.1; NetArchTest 1.3.2; Respawn 7.0.0. `Directory.Build.props`: `net10.0`, nullable+implicit usings, `TreatWarningsAsErrors`, `AnalysisLevel latest-recommended`, `NoWarn NU1603;NU1902;NU1903;CA1000`.

## 5. Source volume

~11,354 lines across `src/` (Api features + Application services + Domain entities + Web.Client pages). `wwwroot/css/app.css` = 3,154 lines (design tokens + components).
