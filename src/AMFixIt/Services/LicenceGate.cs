using AMFixIt.Core.Fixing;
using AMFixIt.Core.Licensing;

namespace AMFixIt.Services;

/// <summary>Pro is on when the licence says so, including the 30 days it keeps working offline.</summary>
public sealed class LicenceGate(LicenceManager licence) : IProGate
{
    public bool IsPro => licence.Current.IsPro;
}
