# Commandes d'amorçage (à adapter ; vérifier les templates avec `dotnet new list`)
```bash
dotnet new sln -n MediaLib
dotnet new classlib -n MediaLib.Domain -o src/MediaLib.Domain
dotnet new classlib -n MediaLib.Application -o src/MediaLib.Application
dotnet new classlib -n MediaLib.Infrastructure -o src/MediaLib.Infrastructure
dotnet new classlib -n MediaLib.Shared -o src/MediaLib.Shared
dotnet new webapi -n MediaLib.Api -o src/MediaLib.Api --use-minimal-apis   # options selon version du template
dotnet new blazor -n MediaLib.Web -o src/MediaLib.Web --interactivity Auto --all-interactive false
dotnet sln add (Get-ChildItem -r **/*.csproj)       # PowerShell ; sous bash : dotnet sln add $(find . -name '*.csproj')

# références (sens autorisé)
dotnet add src/MediaLib.Application reference src/MediaLib.Domain
dotnet add src/MediaLib.Infrastructure reference src/MediaLib.Application src/MediaLib.Domain
dotnet add src/MediaLib.Api reference src/MediaLib.Application src/MediaLib.Infrastructure src/MediaLib.Shared
dotnet add src/MediaLib.Web reference src/MediaLib.Shared
dotnet add src/MediaLib.Web.Client reference src/MediaLib.Shared

# EF Core
dotnet tool install -g dotnet-ef
dotnet ef migrations add Initial -p src/MediaLib.Infrastructure -s src/MediaLib.Api
dotnet ef database update          -p src/MediaLib.Infrastructure -s src/MediaLib.Api

# secrets
dotnet user-secrets init -p src/MediaLib.Api
dotnet user-secrets set "Jwt:Key" "<clé ≥ 32 octets aléatoires>" -p src/MediaLib.Api
```
