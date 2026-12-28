using AMFixIt.Core.Fixing;

namespace AMFixIt.Tests.Fixing;

public class ProFixesTests
{
    [Fact]
    public void Every_fix_that_needs_permission_is_pro_except_un_pausing_a_printer()
    {
        foreach (var kind in Enum.GetValues<FixKind>())
        {
            Assert.Equal(PermissionRules.IsAllowed(kind) && kind != FixKind.ResumePrinter || kind == FixKind.ForgetSavedAddresses, ProFixes.IsPro(kind));
        }
    }

    [Fact]
    public void Every_pro_fix_says_how_to_do_it_by_hand()
    {
        foreach (var kind in Enum.GetValues<FixKind>().Where(k => ProFixes.IsPro(k) || ProFixes.IsOnProScreen(k)))
        {
            Assert.StartsWith("To do it yourself", ProFixes.Steps(kind), StringComparison.Ordinal);
        }
    }
}
