# Règles d'architecture exécutables (à coder dans `MediaLib.ArchTests`)
- `MediaLib.Domain` n'a aucune dépendance vers `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore.*`.
- `MediaLib.Shared` n'a aucune dépendance interne.
- `MediaLib.Web*` ne référence pas `MediaLib.Api`, `MediaLib.Infrastructure`, `MediaLib.Domain`.
- Aucune classe de `MediaLib.Api.Features.*` ne référence `DbContext` directement.
- Toute classe d'endpoint retourne des `TypedResults` (pas `Results.*` non typé).
- Aucune entité du domaine n'apparaît dans une signature publique de `Shared`.
