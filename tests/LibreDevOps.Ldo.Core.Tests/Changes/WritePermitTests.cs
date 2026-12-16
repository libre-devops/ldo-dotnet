using LibreDevOps.Ldo.Core.Changes;

namespace LibreDevOps.Ldo.Core.Tests.Changes;

[TestClass]
public sealed class WritePermitTests
{
    [TestMethod]
    public void A_permit_names_its_change_and_is_spent_once()
    {
        WritePermit permit = new("role-1", 3);

        permit.Use();

        Assert.AreEqual("role-1", permit.Key);
        Assert.AreEqual(3, permit.Position);
        Assert.ThrowsExactly<InvalidOperationException>(permit.Use);
    }
}
