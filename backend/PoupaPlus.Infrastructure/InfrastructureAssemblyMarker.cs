using PoupaPlus.Application;

namespace PoupaPlus.Infrastructure;

public static class InfrastructureAssemblyMarker
{
    public static Type ApplicationBoundaryType => typeof(ApplicationAssemblyMarker);
}
