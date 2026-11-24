# Phase 1 — API : domaine, données, endpoints
**Objectif** : toutes les règles de gestion exécutables et testées (endpoints protégés en phase 2).

## 1.1 Domaine & persistance
- [ ] Entités : Livre, Auteur, Categorie, Emprunt, Utilisateur (`IdentityUser`) — invariants dans le domaine (`02-architecture/02-modele-domaine.md`)
- [ ] `AppDbContext : IdentityDbContext<Utilisateur>`, configurations `IEntityTypeConfiguration<T>`
- [ ] Index unique ISBN ; FK `Restrict` pour auteur/catégorie
- [ ] Migration initiale + seed (10 auteurs, 5 catégories, 30 livres, 3 comptes)

## 1.2 Services
- [ ] `ILivreService` : liste paginée (recherche titre/auteur, filtre catégorie, tri), CRUD
- [ ] `IEmpruntService` : emprunter (5 max, dispo > 0, 21 jours), retour, mes emprunts, en retard
- [ ] Transaction + contrôle de concurrence sur la disponibilité

## 1.3 Endpoints
- [ ] Groupes `MapGroup("/api/livres")`, `/auteurs`, `/categories`, `/emprunts` avec `WithName`, `WithSummary`, `TypedResults`
- [ ] Validation DTO (DataAnnotations avec la validation native Minimal API de .NET 10, ou FluentValidation — ADR 0008)
- [ ] `ProblemDetails` global (`IExceptionHandler`)
- [ ] OpenAPI (`AddOpenApi`/`MapOpenApi`) + Scalar

## Gate de sortie
Tests unitaires domaine, intégration (Testcontainers) sur chaque endpoint, snapshot OpenAPI validé.
