using System.Reflection;
using NetArchTest.Rules;
using Xunit;

namespace MediaLib.ArchTests;

public sealed class ArchitectureTests
{
    private static readonly Assembly DomainAssembly = Assembly.Load("MediaLib.Domain");
    private static readonly Assembly SharedAssembly = Assembly.Load("MediaLib.Shared");
    private static readonly Assembly ApplicationAssembly = Assembly.Load("MediaLib.Application");
    private static readonly Assembly ApiAssembly = Assembly.Load("MediaLib.Api");
    private static readonly Assembly WebAssembly = Assembly.Load("MediaLib.Web");
    private static readonly Assembly WebClientAssembly = Assembly.Load("MediaLib.Web.Client");

    [Fact]
    public void DomainNeDoitPasDependreDeEFOuAspNetCore()
    {
        var dependances = DomainAssembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", dependances);
        Assert.DoesNotContain(dependances, nom => nom.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    [Fact]
    public void ApplicationNeDoitPasDependreDeEFCore()
    {
        var dependances = ApplicationAssembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", dependances);
    }

    [Fact]
    public void SharedNeDoitPasAvoirDeDependancesInternes()
    {
        var resultatDomaine = Types.InAssembly(SharedAssembly)
            .ShouldNot()
            .HaveDependencyOn("MediaLib.Domain")
            .GetResult();

        var resultatApplication = Types.InAssembly(SharedAssembly)
            .ShouldNot()
            .HaveDependencyOn("MediaLib.Application")
            .GetResult();

        Assert.True(resultatDomaine.IsSuccessful, string.Join(Environment.NewLine, resultatDomaine.FailingTypeNames ?? []));
        Assert.True(resultatApplication.IsSuccessful, string.Join(Environment.NewLine, resultatApplication.FailingTypeNames ?? []));
    }

    [Fact]
    public void SharedNeDoitPasExposerLesEntitesDuDomaineDansSesApiPubliques()
    {
        var typesDomaine = DomainAssembly.GetTypes().Select(t => t.FullName!).ToHashSet(StringComparer.Ordinal);

        var signaturesPubliques = SharedAssembly.GetExportedTypes()
            .SelectMany(type => type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .SelectMany(membre => membre switch
            {
                MethodInfo methode => methode.GetParameters().Select(p => p.ParameterType)
                    .Append(methode.ReturnType),
                PropertyInfo propriete => [propriete.PropertyType],
                FieldInfo champ => [champ.FieldType],
                ConstructorInfo constructeur => constructeur.GetParameters().Select(p => p.ParameterType),
                _ => [],
            });

        var typesInterdits = signaturesPubliques
            .SelectMany(type => type.IsGenericType ? type.GetGenericArguments() : [type])
            .Where(type => type.Namespace?.StartsWith("MediaLib.Domain", StringComparison.Ordinal) == true)
            .Select(type => type.FullName!)
            .Where(typesDomaine.Contains)
            .Distinct()
            .ToArray();

        Assert.Empty(typesInterdits);
    }

    [Theory]
    [InlineData("MediaLib.Api")]
    [InlineData("MediaLib.Infrastructure")]
    [InlineData("MediaLib.Domain")]
    public void WebNeDoitPasReferencerLesCouchesInterdites(string nomAssemblage)
    {
        var dependances = WebAssembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

        Assert.DoesNotContain(nomAssemblage, dependances);
    }

    [Theory]
    [InlineData("MediaLib.Api")]
    [InlineData("MediaLib.Infrastructure")]
    [InlineData("MediaLib.Domain")]
    public void WebClientNeDoitPasReferencerLesCouchesInterdites(string nomAssemblage)
    {
        var dependances = WebClientAssembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

        Assert.DoesNotContain(nomAssemblage, dependances);
    }

    [Fact]
    public void LesFeaturesApiNeDoitPasReferencerDbContext()
    {
        var resultat = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespace("MediaLib.Api.Features")
            .ShouldNot()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore")
            .GetResult();

        Assert.True(resultat.IsSuccessful, string.Join(Environment.NewLine, resultat.FailingTypeNames ?? []));
    }
}
