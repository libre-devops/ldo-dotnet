using LibreDevOps.Ldo.Desktop.Settings;

namespace LibreDevOps.Ldo.Desktop.Tests.Settings;

// The other half, a family name from a package, is proven on CI by eng/msix-try.ps1, which starts
// the app from its package and finds its settings folder in the package's own folder.
[TestClass]
public sealed class WindowsPackageTests
{
    [TestMethod]
    public void Tests_run_from_a_folder_so_have_no_package() => Assert.IsNull(WindowsPackage.FamilyName());
}
