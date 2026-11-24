# Observabilité & qualité
- **Logs** : Serilog structuré, `TraceId` corrélé, pas de données personnelles/jetons dans les logs.
- **Traces/métriques** : OpenTelemetry (ASP.NET Core, HttpClient, EF Core, runtime). Métriques métier : `medialib.emprunts.crees`, `medialib.emprunts.refuses{raison}`, `medialib.auth.echecs`.
- **Health checks** : `/health/live` (process), `/health/ready` (DB).
- **Qualité** : analyzers .NET + `AnalysisLevel=latest-recommended`, couverture visée ≥ 80 % sur Domain/Application, mutation testing optionnel (Stryker.NET) sur Domain.
- **Perf** : budget indicatif p95 < 150 ms sur `GET /api/livres` avec 30 livres ; script de charge k6/NBomber optionnel.
