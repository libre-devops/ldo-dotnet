using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Words;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class KqlParserViewModelTests
{
    [TestMethod]
    public void The_licence_is_read_once_it_is_first_shown_and_only_once()
    {
        int reads = 0;
        KqlParserViewModel kql = new(new KqlChecks(), () =>
        {
            reads++;
            return "Apache License\nVersion 2.0, January 2004";
        });
        List<string?> said = [];
        kql.PropertyChanged += (_, changed) => said.Add(changed.PropertyName);

        Assert.AreEqual(0, reads);
        kql.ShowsLicence = true;

        CollectionAssert.Contains(said, nameof(KqlParserViewModel.LicenceText));
        Assert.StartsWith("Apache License", kql.LicenceText);
        Assert.StartsWith("Apache License", kql.LicenceText);
        Assert.AreEqual(1, reads);
    }

    [TestMethod]
    public void A_licence_that_cannot_be_read_says_where_it_is()
    {
        KqlParserViewModel kql = new(new KqlChecks(), () => null);

        Assert.AreEqual(AppTexts.KqlParserLicenceMissing.Format(), kql.LicenceText);
        StringAssert.Contains(kql.LicenceText, "Apache License 2.0", StringComparison.Ordinal);
    }

    [TestMethod]
    public void The_switch_is_the_apps_choice_of_checks() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new KqlParserViewModel(null!, () => null));
}
