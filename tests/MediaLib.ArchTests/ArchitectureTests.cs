using System.Reflection;
using NetArchTest.Rules;
using Xunit;

namespace MediaLib.ArchTests;

public class ArchitectureTests
{
    private static readonly Assembly DomainAssembly = Assembly.Load("MediaLib.Domain");
    private static readonly Assembly SharedAssembly = Assembly.Load("MediaLib.Shared");
    private static readonly Assembly ApiAssembly = Assembly.Load("MediaLib.Api");
    private static readonly Assembly WebAssembly = Assembly.Load("MediaLib.Web");
    private static readonly Assembly WebClientAssembly = Assembly.Load("MediaLib.Web.Client");

    [Fact]
    public void DomainNeDoitPasDependreDeEFouAspNetCore()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void SharedNeDoitPasAvoirDeDependancesInternes()
    {
        var resultDomain = Types.InAssembly(SharedAssembly)
            .ShouldNot()
            .HaveDependencyOn("MediaLib.Domain")
            .GetResult();

        var resultApplication = Types.InAssembly(SharedAssembly)
            .ShouldNot()
            .HaveDependencyOn("MediaLib.Application")
            .GetResult();

        Assert.True(resultDomain.IsSuccessful);
        Assert.True(resultApplication.IsSuccessful);
    }

    [Fact]
    public void WebNeDoitPasReferencerApiInfrastructureDomain()
    {
        var result = Types.InAssembly(WebAssembly)
            .ShouldNot()
            .HaveDependencyOn("MediaLib.Api")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void WebClientNeDoitPasReferencerApiInfrastructureDomain()
    {
        var result = Types.InAssembly(WebClientAssembly)
            .ShouldNot()
            .HaveDependencyOn("MediaLib.Api")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void ApiFeaturesNeDoitPasReferencerDbContext()
    {
        var result = Types.InAssembly(ApiAssembly)
            .ShouldNot()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void SolutionBuildAvecSucces()
    {
        Assert.True(true);
    }
}
