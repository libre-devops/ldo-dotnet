using LibreDevOps.Ldo.App.Detections;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Detections;

[TestClass]
public sealed class DetectionsPageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly List<string> copied = [];
    private readonly List<string> hunts = [];
    private readonly List<ToastEventArgs> toasts = [];
    private readonly Saver saver = new();
    private readonly Picker picker = new();
    private readonly string folder = Path.Join(Path.GetTempPath(), $"ldo-detections-{Guid.NewGuid():N}");

    public DetectionsPageViewModelTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
    }

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public async Task The_rules_are_read_from_graphs_beta_by_name_with_those_defender_turned_off_marked()
    {
        DetectionsPageViewModel page = Page();
        Assert.AreEqual("Read the tenant's custom detection rules.", page.CountText);

        await page.ReadCommand.ExecuteAsync(null);

        Assert.AreEqual("GET graph.microsoft.com/beta/security/rules/detectionRules", network.Asked.Single());
        Assert.AreEqual("6 rules: 4 enabled, 1 disabled, 1 turned off by Defender. 6 shown.", page.CountText);
        Assert.AreEqual(
            "Certutil used to download remote content|Encoded command from an Office app|Kiosk USB mass storage|LSASS memory read by an unsigned process|PowerShell download cradle|RDP from outside the estate",
            string.Join('|', page.Rows.Select(row => row.Name)));
        DetectionRowViewModel office = page.Rows[1];
        Assert.AreEqual(("AUTO", "Turned off by Defender", "Every 1h", "High", "Execution"), (office.StatusKey, office.StatusText, office.ScheduleText, office.SeverityText, office.Tactic));
        Assert.AreEqual(("Continuous", "20 h 0 min ago"), (page.Rows[4].ScheduleText, page.Rows[4].ChangedText));
        Assert.AreEqual("Defender turned 1 rule off itself, usually after its query failed again and again: fix the query before turning it back on.", page.NoteText);
        Assert.AreEqual((PageMark.Attention, "1 rule turned off by Defender"), (page.Mark, page.MarkText));
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public async Task A_status_and_words_narrow_the_rules_and_the_chosen_stays_chosen_if_shown()
    {
        DetectionsPageViewModel page = Page();
        await page.ReadCommand.ExecuteAsync(null);
        page.ChooseCommand.Execute(page.Rows[4]);

        page.ChooseStatusCommand.Execute(page.Statuses[1]);
        Assert.AreEqual("4 shown", $"{page.Rows.Count} shown");
        Assert.AreEqual("PowerShell download cradle", page.Selected!.Name);

        page.ChooseStatusCommand.Execute(page.Statuses[3]);
        page.ChooseStatusCommand.Execute(null);
        Assert.AreEqual("Encoded command from an Office app", page.Rows.Single().Name);
        Assert.IsNull(page.Selected);

        page.ChooseStatusCommand.Execute(page.Statuses[2]);
        Assert.AreEqual("RDP from outside the estate", page.Rows.Single().Name);

        page.ChooseStatusCommand.Execute(page.Statuses[0]);
        page.FilterText = "lsass t1003";
        Assert.AreEqual("LSASS memory read by an unsigned process", page.Rows.Single().Name);
        page.FilterText = "nothing like it";
        Assert.IsFalse(page.HasRows);
        Assert.IsFalse(page.ExportCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task A_rule_chosen_gives_its_settings_its_query_and_it_as_yaml_with_or_without_its_id()
    {
        DetectionsPageViewModel page = Page();
        page.Toasted += (_, note) => toasts.Add(note);
        await page.ReadCommand.ExecuteAsync(null);

        page.ChooseCommand.Execute(page.Rows[0]);

        Assert.AreEqual(
            "Rule Certutil used to download remote content|ID 7506|Status Enabled|Runs Every 3h|Next run 2026-12-16 11:30|Alert Certutil download|Severity Medium|Tactics CommandAndControl|Techniques T1105|About certutil fetching content from the internet, as in incident 4127.|Created 2026-09-17 09:30 by avery.quinn@contoso.example|Changed 2026-12-04 09:30 by avery.quinn@contoso.example",
            string.Join('|', page.Selected!.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.Contains("# Exported from Microsoft Defender XDR by ldo-dotnet on 2026-12-16 09:30Z.\n", page.YamlText);
        Assert.Contains("\nid: \"7506\"\ndisplay_name: Certutil used to download remote content\n", page.YamlText);
        Assert.IsFalse(page.HasNotes);
        page.KeepIds = false;
        Assert.DoesNotContain("id: \"7506\"", page.YamlText);

        page.CopyQueryCommand.Execute(null);
        page.CopyYamlCommand.Execute(null);
        page.OpenHuntCommand.Execute(null);
        Assert.AreEqual((page.Selected.Query, page.YamlText), (copied[0], copied[1]));
        Assert.AreEqual(page.Selected.Query, hunts.Single());
        Assert.AreEqual("Query copied.|YAML copied.", string.Join('|', toasts.Select(note => note.Text)));
        page.ChooseCommand.Execute(page.Rows[0]);
        Assert.AreEqual((string.Empty, false), (page.YamlText, page.HasNotes));
    }

    [TestMethod]
    public async Task A_rule_in_the_legacy_shape_says_what_to_review()
    {
        DetectionsPageViewModel page = Page();
        await page.ReadCommand.ExecuteAsync(null);

        page.ChooseCommand.Execute(page.Rows.Single(row => row.Id == "6120"));

        Assert.AreEqual(("Enabled", "Every 12h", "Exfiltration"), (page.Selected!.StatusText, page.Selected.ScheduleText, page.Selected.Tactic));
        Assert.AreEqual(
            "legacy impactedAssets not converted (the module uses entity_mappings); review: #microsoft.graph.security.impactedDeviceAsset.|legacy responseActions not converted (the module uses automated_actions); review the original rule.",
            string.Join('|', page.Notes));
        Assert.IsTrue(page.HasNotes);
    }

    [TestMethod]
    public async Task A_rule_saved_is_offered_by_its_file_name_and_what_became_of_it_is_said()
    {
        DetectionsPageViewModel page = Page();
        page.Toasted += (_, note) => toasts.Add(note);
        await page.ReadCommand.ExecuteAsync(null);
        page.ChooseCommand.Execute(page.Rows[0]);

        saver.Outcome = SaveOutcome.Saved;
        page.SaveYamlCommand.Execute(null);
        saver.Outcome = SaveOutcome.Failed;
        page.SaveYamlCommand.Execute(null);
        saver.Outcome = SaveOutcome.Cancelled;
        page.SaveYamlCommand.Execute(null);

        FileOffer offer = saver.Offered[0];
        Assert.AreEqual(("certutil-used-to-download-remote-content.yaml", "YAML", "yaml"), (offer.Name, offer.Kind, offer.Extension));
        Assert.AreEqual(page.YamlText, offer.Text);
        Assert.AreEqual("YAML saved.:False|The YAML could not be saved there.:True", string.Join('|', toasts.Select(note => $"{note.Text}:{note.IsFailure}")));
    }

    [TestMethod]
    public async Task The_rules_shown_are_exported_into_a_folder_each_in_its_tactics_folder()
    {
        DetectionsPageViewModel page = Page();
        await page.ReadCommand.ExecuteAsync(null);
        picker.Folder = folder;

        page.ExportCommand.Execute(null);
        string first = page.ExportedText;
        page.ExportCommand.Execute(null);
        string again = page.ExportedText;

        Assert.AreEqual($"Wrote 6 of 6 rules to {folder}. 3 files have TODO(export) comments to review before committing.", first);
        Assert.AreEqual($"Wrote 0 of 6 rules to {folder}. Kept 6 files that were there already: tick Overwrite to replace them.", again);
        Assert.IsTrue(File.Exists(Path.Join(folder, "credential-access", "lsass-memory-read-by-an-unsigned-process.yaml")));
        Assert.IsTrue(File.Exists(Path.Join(folder, "exfiltration", "kiosk-usb-mass-storage.yaml")));
        Assert.AreEqual("Choose the folder to export the rules into", picker.Asked[0]);

        page.Overwrite = true;
        page.FilterText = "certutil";
        page.ExportCommand.Execute(null);
        Assert.AreEqual($"Wrote 1 of 1 rule to {folder}.", page.ExportedText);
    }

    [TestMethod]
    public async Task An_export_with_no_folder_chosen_does_nothing_and_one_that_cannot_write_says_so()
    {
        DetectionsPageViewModel page = Page();
        await page.ReadCommand.ExecuteAsync(null);

        page.ExportCommand.Execute(null);
        Assert.IsFalse(page.HasExported);

        await File.WriteAllTextAsync(folder, "a file where the folder should be");
        try
        {
            picker.Folder = folder;
            page.ExportCommand.Execute(null);
            Assert.StartsWith($"The rules could not be written to {folder}: ", page.ExportedText);
        }
        finally
        {
            File.Delete(folder);
        }
    }

    [TestMethod]
    public async Task A_refusal_says_which_permission_the_rules_need_and_without_hunting_there_is_no_open()
    {
        using DemoNetwork refusing = new(clock, strict: false);
        using ProfileSessions others = new(DemoTenant.Parts(clock, refusing));
        DetectionsPageViewModel page = new(others.For(DemoTenant.Profile), clock, _ => false, saver, picker);
        page.Toasted += (_, note) => toasts.Add(note);
        await page.ReadCommand.ExecuteAsync(null);
        page.ChooseCommand.Execute(page.Rows[0]);
        page.CopyQueryCommand.Execute(null);

        Assert.IsTrue(toasts.Single().IsFailure);
        Assert.IsFalse(page.CanOpenHunt);
        Assert.IsFalse(page.OpenHuntCommand.CanExecute(null));
    }

    [TestMethod]
    public void The_palette_reads_the_rules()
    {
        DetectionsPageViewModel page = Page();

        PaletteItem item = page.PaletteActions.Single();

        Assert.AreEqual(("Read the custom detection rules", "Detections", page, page.ReadCommand), (item.Name, item.Detail, item.Page, item.Action));
    }

    private DetectionsPageViewModel Page() => new(
        sessions.For(DemoTenant.Profile),
        clock,
        text =>
        {
            copied.Add(text);
            return true;
        },
        saver,
        picker,
        hunts.Add);

    private sealed class Saver : IFileSaver
    {
        public List<FileOffer> Offered { get; } = [];

        public SaveOutcome Outcome { get; set; } = SaveOutcome.Saved;

        public SaveOutcome Save(FileOffer offer)
        {
            Offered.Add(offer);
            return Outcome;
        }
    }

    private sealed class Picker : IFilePicker
    {
        public List<string> Asked { get; } = [];

        public string? Folder { get; set; }

        public IReadOnlyList<string> PickToOpen(FilePick pick) => throw new InvalidOperationException("The page never opens files.");

        public string? PickFolder(string title)
        {
            Asked.Add(title);
            return Folder;
        }
    }
}
