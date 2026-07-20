using PoupaPlus.Application;

namespace PoupaPlus.Tests.Architecture;

public sealed class ApplicationBoundaryTests
{
    [Fact]
    public void Application_DoesNotReferenceAspNetCoreOrNpgsql()
    {
        var references = typeof(ApplicationAssemblyMarker).Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.DoesNotContain(references, reference => reference!.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
        Assert.DoesNotContain("Npgsql", references);
    }

    [Fact]
    public void PersistenceContracts_DoNotDeclareAGenericRepository()
    {
        var genericRepository = typeof(ApplicationAssemblyMarker).Assembly
            .GetTypes()
            .SingleOrDefault(type => type.IsInterface && type.Name.StartsWith("IRepository`", StringComparison.Ordinal));

        Assert.Null(genericRepository);
    }
}
