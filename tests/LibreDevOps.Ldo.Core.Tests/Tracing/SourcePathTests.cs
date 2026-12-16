using System.Runtime.CompilerServices;
using LibreDevOps.Ldo.Core.Tracing;

namespace LibreDevOps.Ldo.Core.Tests.Tracing;

[TestClass]
public sealed class SourcePathTests
{
    [TestMethod]
    [DataRow("/home/someone/code/ldo-dotnet/src/LibreDevOps.Ldo.Core/Http/ApiClient.cs", "src/LibreDevOps.Ldo.Core/Http/ApiClient.cs", DisplayName = "a Linux clone")]
    [DataRow(@"C:\Users\you\src\ldo-dotnet\src\LibreDevOps.Ldo.App\Shell\ShellViewModel.cs", "src/LibreDevOps.Ldo.App/Shell/ShellViewModel.cs", DisplayName = "a Windows clone under a folder called src")]
    [DataRow("/_/tests/LibreDevOps.Ldo.Core.Tests/Http/ApiClientTests.cs", "tests/LibreDevOps.Ldo.Core.Tests/Http/ApiClientTests.cs", DisplayName = "a build's mapped path")]
    [DataRow("/home/someone/elsewhere/Thing.cs", "Thing.cs", DisplayName = "outside the repository")]
    [DataRow("Thing.cs", "Thing.cs", DisplayName = "a bare name")]
    public void A_path_is_cut_at_the_repositorys_own_folder_so_no_folder_of_the_builders_is_kept(string path, string cut) =>
        Assert.AreEqual(cut, SourcePath.FromRepositoryRoot(path));

    [TestMethod]
    public void This_files_own_path_is_from_the_repositorys_root() =>
        Assert.AreEqual("tests/LibreDevOps.Ldo.Core.Tests/Tracing/SourcePathTests.cs", SourcePath.FromRepositoryRoot(Here()));

    [TestMethod]
    public void It_takes_no_null() =>
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => SourcePath.FromRepositoryRoot(null!));

    private static string Here([CallerFilePath] string file = "") => file;
}
