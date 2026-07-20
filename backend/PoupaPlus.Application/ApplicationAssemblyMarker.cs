using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Application;

public static class ApplicationAssemblyMarker
{
    public static Type DomainBoundaryType => typeof(TransactionRecord);
}
