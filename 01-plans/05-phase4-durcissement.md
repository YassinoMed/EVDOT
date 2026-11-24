# Phase 4 — Durcissement & livraison
- [ ] Observabilité : Serilog + OpenTelemetry (traces, métriques), health checks `/health/live` et `/health/ready`
- [ ] Perf : index vérifiés, projections `Select` pour les listes, `AsNoTracking`, cache de lecture (HybridCache) sur le catalogue
- [ ] Sécurité : en-têtes (CSP, HSTS, X-Content-Type-Options), `dotnet list package --vulnerable`, revue STRIDE (`02-architecture/04-securite.md`)
- [ ] Résilience : `Microsoft.Extensions.Http.Resilience` sur les clients HTTP
- [ ] Doc : OpenAPI exporté, README, diagrammes à jour, ADR complets
- [ ] Rétrospective et métriques finales (`08-resultats/`)
- [ ] Checklist livrables (`08-resultats/checklist-livrables.md`) à 100 %
