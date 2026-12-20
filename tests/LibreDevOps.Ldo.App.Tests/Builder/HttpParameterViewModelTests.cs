using LibreDevOps.Ldo.App.Builder;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class HttpParameterViewModelTests
{
    // Its Remove button names it, by its name or, while it has none, by its place.
    [TestMethod]
    public void A_parameter_is_named_by_its_name_or_its_place_and_is_blank_with_nothing_in_it()
    {
        HttpParameterViewModel parameter = new() { Number = 2 };
        List<string?> said = [];
        parameter.PropertyChanged += (_, e) => said.Add(e.PropertyName);

        Assert.AreEqual(("parameter 2", "Remove parameter 2", true, "parameter 2"), (parameter.Said, parameter.RemoveName, parameter.IsBlank, parameter.ToString()));

        parameter.Name = " site ";
        parameter.Value = "{site}";

        Assert.AreEqual(("site", "Remove site", false, "site"), (parameter.Said, parameter.RemoveName, parameter.IsBlank, parameter.ToString()));
        Assert.Contains(nameof(HttpParameterViewModel.RemoveName), said);
        Assert.Contains(nameof(HttpParameterViewModel.Said), said);
        Assert.IsTrue(new HttpParameterViewModel(null!, null!).IsBlank);
    }
}
