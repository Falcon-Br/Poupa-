using System.Reflection;
using PoupaPlus.Application;
using PoupaPlus.Domain.Finance;
using PoupaPlus.Infrastructure;

namespace PoupaPlus.Tests.Architecture;

public sealed class DependencyRulesTests
{
    [Fact]
    public void Domain_DoesNotReferenceOtherPoupaPlusLayers()
    {
        AssertDoesNotReference(
            typeof(TransactionRecord).Assembly,
            "PoupaPlus.Api",
            "PoupaPlus.Application",
            "PoupaPlus.Infrastructure");
    }

    [Fact]
    public void Application_DoesNotReferenceApiOrInfrastructure()
    {
        AssertDoesNotReference(
            typeof(ApplicationAssemblyMarker).Assembly,
            "PoupaPlus.Api",
            "PoupaPlus.Infrastructure");
    }

    [Fact]
    public void Infrastructure_DoesNotReferenceApi()
    {
        AssertDoesNotReference(
            typeof(InfrastructureAssemblyMarker).Assembly,
            "PoupaPlus.Api");
    }

    private static void AssertDoesNotReference(Assembly assembly, params string[] forbiddenAssemblies)
    {
        var references = assembly.GetReferencedAssemblies().Select(reference => reference.Name).ToHashSet();

        foreach (var forbiddenAssembly in forbiddenAssemblies)
        {
            Assert.DoesNotContain(forbiddenAssembly, references);
        }
    }
}
