using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.App.Tests.Shell;

[TestClass]
public sealed class ProfilePickerViewModelTests
{
    private const string Tenant = "11111111-2222-3333-4444-555555555555";
    private const string Subscription = "66666666-7777-8888-9999-000000000000";

    private readonly List<string> asked = [];

    [TestMethod]
    public void A_profile_says_how_it_signs_in_and_what_it_points_at_as_the_cli_writes_it()
    {
        ProfileChoice prod = ProfileChoice.Of(new TenantProfile("prod", Tenant, SignInMethod.Interactive, Cloud.Public) { Description = "Production tenant" }, isCurrent: true);
        ProfileChoice platform = ProfileChoice.Of(new TenantProfile("platform", Tenant, SignInMethod.AzureCli, Cloud.Public) { SubscriptionId = Subscription }, isCurrent: false);
        ProfileChoice gov = ProfileChoice.Of(new TenantProfile("gov", Tenant, SignInMethod.Interactive, Cloud.UsGov), isCurrent: false);

        Assert.AreEqual((AppTexts.ProfilesMethodInteractive.Format(), "tenant " + Tenant, "Production tenant", true, true), (prod.MethodText, prod.TargetText, prod.Description, prod.HasDescription, prod.IsCurrent));
        Assert.AreEqual((AppTexts.ProfilesMethodCli.Format(), "subscription " + Subscription, false), (platform.MethodText, platform.TargetText, platform.HasDescription));
        Assert.AreEqual($"tenant {Tenant} (usgov)", gov.TargetText);
    }

    [TestMethod]
    public void Opening_shows_every_profile_with_the_open_one_chosen()
    {
        ProfilePickerViewModel picker = Picker();
        picker.Query = "nothing like it";

        picker.OpenCommand.Execute(null);

        Assert.IsTrue(picker.IsOpen);
        Assert.AreEqual((string.Empty, 3), (picker.Query, picker.Matches.Count));
        Assert.AreEqual("dev", picker.Selected?.Name);
        Assert.AreSame(picker.Current, picker.Selected);
        SpokenLines.AssertEachSaysWhatItIs(picker);
    }

    [TestMethod]
    [DataRow("prod", "prod")]
    [DataRow("PLATFORM sub", "platform")]
    [DataRow("6666", "platform")]
    [DataRow("test tenant", "dev")]
    [DataRow("", "prod dev platform")]
    [DataRow("nothing", "")]
    public void Typing_keeps_the_profiles_whose_name_description_or_target_has_every_word(string query, string expected)
    {
        ProfilePickerViewModel picker = Picker();

        picker.Query = query;

        Assert.AreEqual(expected, string.Join(' ', picker.Matches.Select(choice => choice.Name)));
        Assert.AreEqual(expected.Length == 0, picker.HasNoMatches);
        Assert.AreEqual(picker.Matches.FirstOrDefault(), picker.Selected);
    }

    [TestMethod]
    public void The_arrows_move_the_choice_and_stop_at_either_end()
    {
        ProfilePickerViewModel picker = Picker();
        picker.OpenCommand.Execute(null);

        picker.MoveDownCommand.Execute(null);
        picker.MoveDownCommand.Execute(null);
        string last = picker.Selected!.Name;
        picker.MoveUpCommand.Execute(null);
        picker.MoveUpCommand.Execute(null);
        picker.MoveUpCommand.Execute(null);

        Assert.AreEqual(("platform", "prod"), (last, picker.Selected.Name));
        picker.Query = "nothing";
        picker.MoveDownCommand.Execute(null);
        Assert.IsNull(picker.Selected);
    }

    [TestMethod]
    public void Enter_switches_to_the_chosen_profile_and_closes_and_the_open_one_only_closes()
    {
        ProfilePickerViewModel picker = Picker();
        picker.OpenCommand.Execute(null);

        picker.ChooseCommand.Execute(null);
        Assert.AreEqual((false, 0), (picker.IsOpen, asked.Count));

        picker.OpenCommand.Execute(null);
        picker.MoveDownCommand.Execute(null);
        picker.ChooseCommand.Execute(null);

        Assert.AreEqual("platform", string.Join(' ', asked));
        Assert.IsFalse(picker.IsOpen);
    }

    [TestMethod]
    public void A_refused_switch_keeps_the_picker_open_saying_why()
    {
        ProfilePickerViewModel picker = Picker(refuseWith: "A run is under way.");
        picker.OpenCommand.Execute(null);

        picker.ChooseCommand.Execute(picker.Choices[0]);

        Assert.AreEqual((true, true, "A run is under way."), (picker.IsOpen, picker.IsRefused, picker.RefusedText));
        picker.OpenCommand.Execute(null);
        Assert.IsFalse(picker.IsRefused);
    }

    [TestMethod]
    public void Nothing_chosen_and_nothing_matching_does_nothing()
    {
        ProfilePickerViewModel picker = Picker();
        picker.OpenCommand.Execute(null);
        picker.Query = "nothing";

        picker.ChooseCommand.Execute(null);

        Assert.AreEqual((true, 0), (picker.IsOpen, asked.Count));
        picker.CloseCommand.Execute(null);
        Assert.IsFalse(picker.IsOpen);
        Assert.ThrowsExactly<ArgumentNullException>(() => ProfileChoice.Of(null!, false));
        Assert.ThrowsExactly<ArgumentNullException>(() => ProfilePickerViewModel.Matching(null!, string.Empty));
    }

    private ProfilePickerViewModel Picker(string? refuseWith = null) => new(
        [
            new ProfileChoice("prod", "Interactive", "tenant " + Tenant, "Production", false),
            new ProfileChoice("dev", "Interactive", "tenant " + Tenant, "The test tenant", true),
            new ProfileChoice("platform", "Azure CLI", "subscription " + Subscription, string.Empty, false),
        ],
        name =>
        {
            asked.Add(name);
            return refuseWith;
        });
}
