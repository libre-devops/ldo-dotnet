using LibreDevOps.Ldo.App.Builder;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class PickOptionTests
{
    [TestMethod]
    public void An_option_is_read_out_as_its_name_then_its_detail_when_it_has_one()
    {
        PickOption role = new("entra|Security Reader|", "Security Reader", "Entra, Directory");
        PickOption type = new("Task", "Task", string.Empty);

        Assert.AreEqual(("Security Reader, Entra, Directory", true), (role.ToString(), role.HasDetail));
        Assert.AreEqual(("Task", false), (type.ToString(), type.HasDetail));
    }
}
