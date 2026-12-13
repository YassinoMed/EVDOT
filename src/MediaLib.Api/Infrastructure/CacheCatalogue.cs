namespace MediaLib.Api.Infrastructure;

using MediaLib.Shared.Dto;
using Microsoft.Extensions.Caching.Hybrid;

/// <summary>
/// Cache de lecture du catalogue (ADR 0019) : clé = filtre sérialisé, tag partagé
/// « catalogue » invalidé par le middleware de l'API après toute écriture /api.
/// </summary>
public static class CacheCatalogue
{
    public const string Tag = "catalogue";

    public static readonly HybridCacheEntryOptions Options = new()
    {
        Expiration = TimeSpan.FromSeconds(60),
        LocalCacheExpiration = TimeSpan.FromSeconds(60),
    };

    public static string Cle(LivreFiltre filtre) =>
        $"livres|{filtre.Titre}|{filtre.Auteur}|{filtre.CategorieId}|{filtre.Page}|{filtre.Taille}|{filtre.Tri}|{filtre.Sens}";
}
