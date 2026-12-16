using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Intune;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Devices;

/// <summary>How much a note about a device matters.</summary>
public enum NoteLevel
{
    /// <summary>No warning: its records look right.</summary>
    Fine,

    /// <summary>Worth knowing, not wrong.</summary>
    Info,

    /// <summary>Worth a look.</summary>
    Warning,
}

/// <summary>Something about a device, from what Entra, Defender and Intune hold for it.</summary>
/// <param name="Level">How much it matters.</param>
/// <param name="Text">What it is.</param>
public sealed record DeviceNote(NoteLevel Level, Phrase Text);

/// <summary>
/// What looks wrong about a device across Entra ID, Defender for Endpoint and Intune, as
/// <c>ldo devices show</c> says it: stale registrations, a sensor quiet or unhealthy, a record
/// linked to an Entra object of another name, and not compliant. A service not read says nothing.
/// </summary>
public static class DeviceNotes
{
    /// <summary>How long Defender can go without seeing a device before it is worth a look.</summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromDays(7);

    /// <summary>The notes on a device, warnings first.</summary>
    /// <param name="defender">What Defender holds for it, or null when it was not read.</param>
    /// <param name="entra">Its Entra objects, or null when Entra was not read.</param>
    /// <param name="intune">Its Intune records, the most recently synced first, or null when Intune was not read.</param>
    /// <param name="now">The time now.</param>
    /// <returns>The notes: one saying its records look right when no warning is among them.</returns>
    public static IReadOnlyList<DeviceNote> Of(MachineLookup? defender, IReadOnlyList<EntraDevice>? entra, IReadOnlyList<ManagedDevice>? intune, DateTimeOffset now)
    {
        List<DeviceNote> notes = [];
        if (entra is not null)
        {
            notes.AddRange(OfEntra(entra));
        }

        if (defender is not null)
        {
            notes.AddRange(OfDefender(defender, entra ?? [], now));
        }

        if (intune is not null)
        {
            notes.AddRange(OfIntune(intune, entra ?? []));
        }

        if (!notes.Any(note => note.Level == NoteLevel.Warning))
        {
            notes.Add(new DeviceNote(NoteLevel.Fine, CloudTexts.DeviceNoteFine.With()));
        }

        return [.. notes.OrderByDescending(note => note.Level)];
    }

    private static List<DeviceNote> OfEntra(IReadOnlyList<EntraDevice> entra)
    {
        if (entra.Count == 0)
        {
            return [Warning(CloudTexts.DeviceNoteNoEntra.With())];
        }

        List<DeviceNote> notes = [];
        if (entra.Count > 1)
        {
            notes.Add(Warning(CloudTexts.DeviceNoteEntraMany.With(new TextValue("count", entra.Count))));
        }

        notes.AddRange(entra.Where(device => device.Enabled is false).Select(device => Warning(CloudTexts.DeviceNoteEntraDisabled.With(new TextValue("id", device.Id)))));
        return notes;
    }

    private static List<DeviceNote> OfDefender(MachineLookup lookup, IReadOnlyList<EntraDevice> entra, DateTimeOffset now)
    {
        if (lookup.Newest is not { } machine)
        {
            return [Warning(CloudTexts.DeviceNoteNoDefender.With())];
        }

        List<DeviceNote> notes = [];
        if (lookup.HasDuplicates)
        {
            notes.Add(Warning(CloudTexts.DeviceNoteDefenderMany.With(new TextValue("count", lookup.Records.Count))));
        }

        if (!string.Equals(machine.Onboarding, "Onboarded", StringComparison.OrdinalIgnoreCase))
        {
            notes.Add(Warning(CloudTexts.DeviceNoteOnboarding.With(new TextValue("status", Or(machine.Onboarding)))));
        }

        if (!string.Equals(machine.Health, "Active", StringComparison.OrdinalIgnoreCase))
        {
            notes.Add(Warning(CloudTexts.DeviceNoteHealth.With(new TextValue("health", Or(machine.Health)))));
        }

        if (machine.LastSeen is { } seen && now - seen > StaleAfter)
        {
            notes.Add(Warning(CloudTexts.DeviceNoteQuiet.With(new TextValue("days", (int)(now - seen).TotalDays))));
        }

        notes.AddRange(Linked(machine.EntraDeviceId, entra, CloudTexts.DeviceNoteDefenderNoEntra, CloudTexts.DeviceNoteDefenderLinked));
        return notes;
    }

    private static List<DeviceNote> OfIntune(IReadOnlyList<ManagedDevice> intune, IReadOnlyList<EntraDevice> entra)
    {
        if (intune.Count == 0)
        {
            return [new DeviceNote(NoteLevel.Info, CloudTexts.DeviceNoteNoIntune.With())];
        }

        ManagedDevice newest = intune[0];
        List<DeviceNote> notes = [];
        if (intune.Count > 1)
        {
            notes.Add(Warning(CloudTexts.DeviceNoteIntuneMany.With(new TextValue("count", intune.Count))));
        }

        if (!newest.IsCompliant)
        {
            notes.Add(Warning(CloudTexts.DeviceNoteNotCompliant.With(new TextValue("state", Or(newest.Compliance)))));
        }

        if (newest.EntraDeviceId.Length > 0)
        {
            notes.AddRange(Linked(newest.EntraDeviceId, entra, null, CloudTexts.DeviceNoteIntuneLinked));
        }

        return notes;
    }

    // A record linked to an Entra device id that none of the Entra objects with this name has.
    private static List<DeviceNote> Linked(string entraDeviceId, IReadOnlyList<EntraDevice> entra, TextEntry? unlinked, TextEntry elsewhere)
    {
        if (entraDeviceId.Length == 0)
        {
            return unlinked is null ? [] : [new DeviceNote(NoteLevel.Info, unlinked.With())];
        }

        bool ours = entra.Any(device => string.Equals(device.DeviceId, entraDeviceId, StringComparison.OrdinalIgnoreCase));
        return entra.Count == 0 || ours ? [] : [Warning(elsewhere.With(new TextValue("id", entraDeviceId)))];
    }

    private static DeviceNote Warning(Phrase text) => new(NoteLevel.Warning, text);

    private static string Or(string value) => value.Length > 0 ? value : "-";
}
