using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Devices;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Intune;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Devices;

[TestClass]
public sealed class DeviceNotesTests
{
    private const string Linked = "3f1d2c4b-6a7e-4b8f-9c0d-1e2f3a4b5c6d";
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);

    [TestMethod]
    public void A_device_as_it_should_be_in_all_three_looks_fine()
    {
        IReadOnlyList<DeviceNote> notes = DeviceNotes.Of(Defender(Machine(Linked)), [Entra(Linked)], [Intune("compliant", Linked)], Now);

        Assert.AreEqual("Fine: No issues found in Defender, Entra or Intune.", Said(notes));
    }

    [TestMethod]
    public void A_device_in_none_says_so_for_each_with_intune_only_worth_knowing()
    {
        IReadOnlyList<DeviceNote> notes = DeviceNotes.Of(new MachineLookup("x", null, []), [], [], Now);

        Assert.AreEqual("Warning: Not found in Entra.|Warning: Not found in Defender.|Info: Not enrolled in Intune.", Said(notes));
    }

    [TestMethod]
    public void Stale_registrations_a_disabled_object_and_records_linked_elsewhere_are_each_worth_a_look()
    {
        Machine quiet = Machine("other-entra-id") with { Health = "Inactive", Onboarding = "InsufficientInfo", LastSeen = Now.AddDays(-12) };
        MachineLookup twice = new("lt-01", "lt-01", [quiet, Machine(Linked)]);

        IReadOnlyList<DeviceNote> notes = DeviceNotes.Of(twice, [Entra(Linked), Entra("older") with { Enabled = false, Id = "o2" }], [Intune("inGracePeriod", "elsewhere"), Intune("compliant", Linked)], Now);

        Assert.AreEqual(
            "Warning: 2 Entra objects have this name. The older ones are likely stale registrations."
            + "|Warning: Entra object o2 is disabled."
            + "|Warning: 2 Defender records. Showing the newest."
            + "|Warning: Defender onboarding status: InsufficientInfo."
            + "|Warning: Defender health status: Inactive."
            + "|Warning: Last seen by Defender 12 days ago."
            + "|Warning: Defender links this device to Entra device other-entra-id, which doesn't match any Entra object with this name."
            + "|Warning: 2 Intune records. Showing the most recently synced."
            + "|Warning: Intune compliance state: inGracePeriod."
            + "|Warning: Intune links this device to Entra device elsewhere, which doesn't match any Entra object with this name.",
            Said(notes));
    }

    [TestMethod]
    public void A_device_defender_cannot_link_to_entra_is_worth_knowing_and_a_service_not_read_says_nothing()
    {
        IReadOnlyList<DeviceNote> notes = DeviceNotes.Of(Defender(Machine(string.Empty) with { Health = "active", Onboarding = "onboarded" }), null, null, Now);

        Assert.AreEqual("Info: Defender has no Entra device ID for this device. It isn't Entra joined or registered.|Fine: No issues found in Defender, Entra or Intune.", Said(notes));
    }

    [TestMethod]
    public void A_link_is_only_checked_against_entra_when_entra_has_the_name()
    {
        IReadOnlyList<DeviceNote> notes = DeviceNotes.Of(Defender(Machine("anything")), null, [Intune("", "anything")], Now);

        Assert.AreEqual("Warning: Intune compliance state: -.", Said(notes));
    }

    private static MachineLookup Defender(Machine machine) => new(machine.Name, machine.Name, [machine]);

    private static Machine Machine(string entraDeviceId) =>
        new("0123456789abcdef0123456789abcdef01234567", "lt-01", "Active", "Onboarded", Now.AddMinutes(-5), null, "Windows11", "24H2", null, [], "Low", "Low", "", "", entraDeviceId, "", "");

    private static EntraDevice Entra(string deviceId) => new("o1", "lt-01", deviceId, "Windows", "10", true, "AzureAd", Now);

    private static ManagedDevice Intune(string compliance, string entraDeviceId) =>
        new("i1", "lt-01", "Windows", "10", compliance, "mdm", Now, Now, entraDeviceId, "", "", "company");

    private static string Said(IReadOnlyList<DeviceNote> notes) => string.Join('|', notes.Select(note => $"{note.Level}: {note.Text}"));
}
