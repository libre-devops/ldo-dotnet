using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.Core.Tests.Fields;

[TestClass]
public sealed class GuidsTests
{
    [TestMethod]
    [DataRow("0f2b8a1c-3d4e-4f50-8a9b-0c1d2e3f4a5b", true)]
    [DataRow(" 0F2B8A1C-3D4E-4F50-8A9B-0C1D2E3F4A5B ", true)]
    [DataRow("0f2b8a1c-3d4e-4f50-8a9b-0c1d2e3f4a5b\n x", false)]
    [DataRow("0f2b8a1c3d4e4f508a9b0c1d2e3f4a5b", false)]
    [DataRow("{0f2b8a1c-3d4e-4f50-8a9b-0c1d2e3f4a5b}", false)]
    [DataRow("0f2b8a1c-3d4e-4f50-8a9b-0c1d2e3f4a5b/../x", false)]
    [DataRow("", false)]
    public void Only_the_plain_form_is_a_guid(string text, bool isOne) => Assert.AreEqual(isOne, Guids.IsGuid(text));

    [TestMethod]
    public void A_guid_is_given_back_trimmed_in_lower_case() =>
        Assert.AreEqual("0f2b8a1c-3d4e-4f50-8a9b-0c1d2e3f4a5b", Guids.Require(" 0F2B8A1C-3D4E-4F50-8A9B-0C1D2E3F4A5B\n", "an object id"));

    [TestMethod]
    public void Anything_else_is_refused_saying_what_it_should_be()
    {
        InputException error = Assert.ThrowsExactly<InputException>(() => Guids.Require("web01", "an object id"));

        Assert.AreEqual("'web01' isn't an object id. Expected a GUID, such as 00000000-0000-0000-0000-000000000000.", error.Message);
    }
}
