using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Approvals;
using LibreDevOps.Ldo.App.Incidents;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Devices;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Intune;

namespace LibreDevOps.Ldo.App.Devices;

/// <summary>
/// The device chosen as Entra ID and Intune hold it, beside Defender's record, and what looks
/// wrong across the three, as <c>ldo devices show</c> says it. Entra and Intune are read side by
/// side, and one refused leaves the other shown.
/// </summary>
public sealed partial class DeviceRecordsViewModel : ObservableObject
{
    private readonly EntraDeviceReader entra;
    private readonly ManagedDeviceReader intune;
    private readonly string name;
    private readonly MachineLookup? defender;
    private readonly TimeProvider clock;

    /// <summary>Makes the records of one device, not yet read.</summary>
    /// <param name="entra">Reads Entra.</param>
    /// <param name="intune">Reads Intune.</param>
    /// <param name="name">The device's name, as asked or as Defender has it.</param>
    /// <param name="defender">What Defender holds for the name, or null when it was not read.</param>
    /// <param name="clock">The time now.</param>
    public DeviceRecordsViewModel(EntraDeviceReader entra, ManagedDeviceReader intune, string name, MachineLookup? defender, TimeProvider clock)
    {
        this.entra = entra;
        this.intune = intune;
        this.name = name;
        this.defender = defender;
        this.clock = clock;
    }

    /// <summary>Whether they have been read, or are being read.</summary>
    public bool IsRead { get; private set; }

    /// <summary>Whether they are being read.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>What looks wrong, or that nothing does: warnings first.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<NoteLineViewModel> Notes { get; private set; } = [];

    /// <summary>Its objects in Entra, the most recently signed in first.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<EntraLineViewModel> EntraLines { get; private set; } = [];

    /// <summary>Said when Entra has none.</summary>
    [ObservableProperty]
    public partial string EntraText { get; private set; } = string.Empty;

    /// <summary>Why Entra, or a device's groups, could not be read, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEntraProblem))]
    public partial string EntraProblem { get; private set; } = string.Empty;

    /// <summary>Whether Entra could not be read.</summary>
    public bool HasEntraProblem => EntraProblem.Length > 0;

    /// <summary>Its records in Intune, the most recently synced first.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<IntuneLineViewModel> IntuneLines { get; private set; } = [];

    /// <summary>Said when Intune has none.</summary>
    [ObservableProperty]
    public partial string IntuneText { get; private set; } = string.Empty;

    /// <summary>Why Intune could not be read, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasIntuneProblem))]
    public partial string IntuneProblem { get; private set; } = string.Empty;

    /// <summary>Whether Intune could not be read.</summary>
    public bool HasIntuneProblem => IntuneProblem.Length > 0;

    /// <summary>Reads Entra, with each object's groups, and Intune, side by side, then says what looks wrong.</summary>
    /// <param name="cancellationToken">Stops the reads.</param>
    /// <returns>When all are done.</returns>
    public async Task ReadAsync(CancellationToken cancellationToken)
    {
        IsRead = true;
        IsLoading = true;
        try
        {
            Task<IReadOnlyList<EntraDevice>?> inEntra = ReadEntraAsync(cancellationToken);
            Task<IReadOnlyList<ManagedDevice>?> inIntune = ReadIntuneAsync(cancellationToken);
            await Task.WhenAll(inEntra, inIntune);
            Notes = Noted(await inEntra, await inIntune);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task<IReadOnlyList<EntraDevice>?> ReadEntraAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<EntraDevice> devices;
        try
        {
            devices = await entra.FindAsync(name, cancellationToken);
        }
        catch (LdoException error)
        {
            EntraProblem = Said(error);
            return null;
        }

        IReadOnlyList<EntraGroup>?[] groups = await Task.WhenAll(devices.Select(device => GroupsAsync(device, cancellationToken)));
        DateTimeOffset now = clock.GetUtcNow();
        EntraLines = [.. devices.Select((device, index) => new EntraLineViewModel(device, groups[index], now))];
        EntraText = devices.Count == 0 ? AppTexts.DevicesEntraNone.Format() : string.Empty;
        return devices;
    }

    // A device's groups, or null with the problem said once when they cannot be read.
    private async Task<IReadOnlyList<EntraGroup>?> GroupsAsync(EntraDevice device, CancellationToken cancellationToken)
    {
        try
        {
            return await entra.GroupsAsync(device, cancellationToken);
        }
        catch (LdoException error)
        {
            EntraProblem = Said(error);
            return null;
        }
    }

    private async Task<IReadOnlyList<ManagedDevice>?> ReadIntuneAsync(CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<ManagedDevice> devices = await intune.FindAsync(name, cancellationToken);
            DateTimeOffset now = clock.GetUtcNow();
            IntuneLines = [.. devices.Select(device => new IntuneLineViewModel(device, now))];
            IntuneText = devices.Count == 0 ? AppTexts.DevicesIntuneNone.Format() : string.Empty;
            return devices;
        }
        catch (LdoException error)
        {
            IntuneProblem = Said(error);
            return null;
        }
    }

    // What the three hold, with a service that could not be read said first: nothing is said to
    // look fine while part of the picture is missing.
    private List<NoteLineViewModel> Noted(IReadOnlyList<EntraDevice>? inEntra, IReadOnlyList<ManagedDevice>? inIntune)
    {
        List<NoteLineViewModel> notes = [];
        if (inEntra is null)
        {
            notes.Add(new NoteLineViewModel(NoteLevel.Warning, AppTexts.DevicesNoteEntraUnread.Format()));
        }

        if (inIntune is null)
        {
            notes.Add(new NoteLineViewModel(NoteLevel.Warning, AppTexts.DevicesNoteIntuneUnread.Format()));
        }

        // With a service unread, nothing is said to look right.
        bool missing = notes.Count > 0;
        notes.AddRange(DeviceNotes.Of(defender, inEntra, inIntune, clock.GetUtcNow())
            .Where(note => !missing || note.Level != NoteLevel.Fine)
            .Select(note => new NoteLineViewModel(note.Level, note.Text.ToString())));
        return notes;
    }

    private static string Said(LdoException error)
    {
        Problem problem = Problem.From(error);
        return string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>());
    }
}

/// <summary>Something about the device chosen.</summary>
/// <param name="Level">How much it matters.</param>
/// <param name="Text">What it is.</param>
public sealed record NoteLineViewModel(NoteLevel Level, string Text)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Text;
}

/// <summary>One of the device's objects in Entra.</summary>
public sealed class EntraLineViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Title;

    /// <summary>Makes the line.</summary>
    /// <param name="device">The object.</param>
    /// <param name="groups">The groups it is in, or null when they could not be read.</param>
    /// <param name="now">The time now.</param>
    public EntraLineViewModel(EntraDevice device, IReadOnlyList<EntraGroup>? groups, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(device);
        Device = device;
        Title = string.Join(" · ", Trust(device.TrustType), device.Enabled is false ? AppTexts.DevicesEntraDisabled.Format() : AppTexts.DevicesEntraEnabled.Format());
        Caption = AppTexts.DevicesEntraCaption.Format(
            new TextValue("os", $"{device.OperatingSystem} {device.OsVersion}".Trim()),
            new TextValue("ago", ApprovalRowViewModel.Ago(device.LastSignIn, now)));
        GroupsText = groups switch
        {
            null => string.Empty,
            [] => AppTexts.DevicesEntraNoGroups.Format(),
            _ => AppTexts.DevicesEntraGroups.Format(new TextValue("groups", string.Join(", ", groups.Select(Named)))),
        };
        IsDisabled = device.Enabled is false;
    }

    /// <summary>The object.</summary>
    public EntraDevice Device { get; }

    /// <summary>How it is joined, and whether it is enabled.</summary>
    public string Title { get; }

    /// <summary>Its operating system, and when it last signed in.</summary>
    public string Caption { get; }

    /// <summary>The groups it is in, or empty when they could not be read.</summary>
    public string GroupsText { get; }

    /// <summary>Whether there are groups to say.</summary>
    public bool HasGroupsText => GroupsText.Length > 0;

    /// <summary>Whether it is disabled.</summary>
    public bool IsDisabled { get; }

    private static string Trust(string trust) => trust switch
    {
        "AzureAd" => AppTexts.DevicesTrustJoined.Format(),
        "ServerAd" => AppTexts.DevicesTrustHybrid.Format(),
        "Workplace" => AppTexts.DevicesTrustRegistered.Format(),
        _ => IncidentWords.Words(trust),
    };

    private static string Named(EntraGroup group) =>
        group.IsDynamic ? AppTexts.DevicesEntraDynamic.Format(new TextValue("name", group.Name)) : group.Name;
}

/// <summary>One of the device's records in Intune.</summary>
public sealed class IntuneLineViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Caption;

    /// <summary>Makes the line.</summary>
    /// <param name="device">The record.</param>
    /// <param name="now">The time now.</param>
    public IntuneLineViewModel(ManagedDevice device, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(device);
        Device = device;
        ComplianceText = Compliance(device.Compliance);
        IsCompliant = device.IsCompliant;
        Caption = AppTexts.DevicesIntuneCaption.Format(
            new TextValue("agent", device.ManagementAgent == "mdm" ? "MDM" : IncidentWords.Words(device.ManagementAgent)),
            new TextValue("ago", ApprovalRowViewModel.Ago(device.LastSync, now)),
            new TextValue("owner", IncidentWords.Words(device.Owner)));
        UserText = string.Join(" · ", new[] { device.User, device.SerialNumber.Length > 0 ? AppTexts.DevicesIntuneSerial.Format(new TextValue("serial", device.SerialNumber)) : string.Empty }.Where(part => part.Length > 0));
    }

    /// <summary>The record.</summary>
    public ManagedDevice Device { get; }

    /// <summary>Its compliance, in words.</summary>
    public string ComplianceText { get; }

    /// <summary>Whether Intune rates it compliant.</summary>
    public bool IsCompliant { get; }

    /// <summary>What manages it, when it last synced, and who owns it.</summary>
    public string Caption { get; }

    /// <summary>Its primary user and serial number.</summary>
    public string UserText { get; }

    private static string Compliance(string state) => state switch
    {
        "compliant" => AppTexts.DevicesCompliant.Format(),
        "noncompliant" => AppTexts.DevicesNotCompliant.Format(),
        "inGracePeriod" => AppTexts.DevicesGracePeriod.Format(),
        _ => IncidentWords.Words(state),
    };
}
