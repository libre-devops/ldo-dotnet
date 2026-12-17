using System.Text;
using LibreDevOps.Ldo.App.Analyzer;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Demo.Analyzer;
using LibreDevOps.Ldo.MicrosoftCloud.Analyzer;

namespace LibreDevOps.Ldo.App.Tests.Analyzer;

[TestClass]
public sealed class AnalyzerPageViewModelTests
{
    private readonly Picker picker = new();
    private readonly List<string> copied = [];
    private readonly List<string> read = [];
    private readonly List<ToastEventArgs> toasts = [];

    [TestMethod]
    public void Before_anything_is_open_it_says_how_to_open_results()
    {
        AnalyzerPageViewModel page = Page();

        Assert.AreEqual("Open analyzer result files, or drop them here.", page.CountText);
        Assert.AreEqual((false, true, PageMark.None), (page.HasDevices, page.HasNoDevices, page.Mark));
    }

    [TestMethod]
    public async Task Results_chosen_are_read_and_listed_by_device_errors_first()
    {
        AnalyzerPageViewModel page = Page();
        picker.Answer = ["C:/results/laptop.zip", "C:/results/server.zip"];

        await page.OpenCommand.ExecuteAsync(null);

        Assert.AreEqual("Open MDE Client Analyzer results|Analyzer results|*.zip *.xml", picker.Asked.Single());
        Assert.AreEqual("C:/results/laptop.zip C:/results/server.zip", string.Join(' ', read));
        Assert.AreEqual("2 devices: 2 errors, 2 warnings. 8 shown.", page.CountText);
        Assert.AreEqual(
            "lt-con-0087 Error Sense service|lt-con-0087 Warning Security intelligence version|lt-con-0087 Info EDR cloud (command and control)|web01.contoso.example Error Antivirus cloud|web01.contoso.example Warning Anti-spoofing|web01.contoso.example Info EDR cloud (command and control)|web01.contoso.example Info EDR cloud (cyber data)|web01.contoso.example Info Defender processes",
            string.Join('|', page.FindingRows.Select(row => $"{row.Host} {row.SeverityText} {row.Check}")));
        AnalyzerDeviceViewModel laptop = page.Devices[0];
        Assert.AreEqual(("lt-con-0087", "Windows, lt-con-0087-MDEClientAnalyzerResult.zip", "Collected 12/15/2026 16:42:10, analyzer 02Nov2026"), (laptop.Host, laptop.FromText, laptop.RunText));
        Assert.AreEqual(("1 error", "1 warning", "1 informational"), (laptop.ErrorsText, laptop.WarningsText, laptop.InformationalText));
        Assert.AreEqual("Linux, web01-mde_support.zip", page.Devices[1].FromText);
        Assert.AreEqual((PageMark.Attention, "2 devices have errors or warnings"), (page.Mark, page.MarkText));
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public void A_finding_chosen_gives_the_rest_of_it_and_copies_with_what_to_do()
    {
        AnalyzerPageViewModel page = Demo();
        page.Toasted += (_, note) => toasts.Add(note);
        AnalyzerFindingRowViewModel sense = page.FindingRows[0];

        page.ChooseCommand.Execute(sense);

        Assert.AreEqual("Device lt-con-0087|Severity Error|Category Services|Check Sense service|ID 122001", string.Join('|', page.Selected!.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual(("ERROR", "The Sense service is stopped: the device sends no EDR data"), (sense.SeverityKey, sense.Result));
        Assert.AreEqual("Start it, then read the onboarding troubleshooting (https://learn.microsoft.com/defender-endpoint/troubleshoot-onboarding) page if it stops again.", sense.GuidanceText);
        page.CopyFindingCommand.Execute(null);
        Assert.AreEqual(
            "lt-con-0087: Error, Services, Sense service (122001)\nThe Sense service is stopped: the device sends no EDR data\nStart it, then read the onboarding troubleshooting (https://learn.microsoft.com/defender-endpoint/troubleshoot-onboarding) page if it stops again.",
            copied.Single());
        Assert.AreEqual(("Finding copied.", false), (toasts.Single().Text, toasts.Single().IsFailure));
        page.ChooseCommand.Execute(sense);
        Assert.IsNull(page.Selected);
    }

    [TestMethod]
    public void Severities_a_device_and_words_narrow_the_findings_and_the_chosen_stays_chosen_if_shown()
    {
        AnalyzerPageViewModel page = Demo();
        page.ChooseCommand.Execute(page.FindingRows[1]);

        page.ChooseSeverityCommand.Execute(page.Severities[1]);
        Assert.AreEqual("Error Warning Warning Error Warning", string.Join(' ', page.FindingRows.Select(row => row.SeverityText)));
        Assert.AreEqual(("lt-con-0087", "Security intelligence version"), (page.Selected!.Host, page.Selected.Check));

        page.ChooseSeverityCommand.Execute(page.Severities[2]);
        page.ChooseSeverityCommand.Execute(null);
        Assert.AreEqual("Sense service|Antivirus cloud", string.Join('|', page.FindingRows.Select(row => row.Check)));

        page.ChooseDeviceCommand.Execute(page.Devices[0]);
        Assert.IsNull(page.Selected, "The laptop's warning is no longer shown.");
        page.ChooseDeviceCommand.Execute(page.Devices[0]);
        page.ChooseDeviceCommand.Execute(page.Devices[2]);
        Assert.AreEqual("Antivirus cloud", page.FindingRows.Single().Check);
        page.ChooseDeviceCommand.Execute(page.Devices[0]);
        Assert.AreEqual("Sense service", page.FindingRows.Single().Check);

        page.ChooseSeverityCommand.Execute(page.Severities[0]);
        page.FilterText = "intelligence 7";
        Assert.AreEqual("Security intelligence version", page.FindingRows.Single().Check);
        page.ChooseDeviceCommand.Execute(page.Devices[0]);
        Assert.AreEqual("3 devices: 2 errors, 3 warnings. 2 shown.", page.CountText);
    }

    [TestMethod]
    public void Facts_are_shown_device_by_device_with_the_analyzers_judgement()
    {
        AnalyzerPageViewModel page = Demo();

        page.ChooseViewCommand.Execute(page.Views[1]);
        page.ChooseViewCommand.Execute(null);

        Assert.AreEqual((false, false, true), (page.ShowsFindings, page.HasFindings, page.HasFacts));
        AnalyzerFactRowViewModel sense = page.FactRows.Single(row => row.Name == "Sense service Status" && row.Host == "lt-con-0087");
        Assert.AreEqual(("EDR", "Stopped", "High", true), (sense.Section, sense.Value, sense.Alert, sense.IsHigh));
        Assert.AreEqual("3 devices: 2 errors, 3 warnings. 26 shown.", page.CountText);
        page.FilterText = "ubuntu";
        Assert.AreEqual("web01.contoso.example Device OS Version", page.FactRows.Single() is var only ? $"{only.Host} {only.Section} {only.Name}" : null);
        page.ChooseViewCommand.Execute(page.Views[0]);
        Assert.AreEqual((false, false), (page.HasFindings, page.HasFacts), "No finding mentions Ubuntu.");
        page.FilterText = string.Empty;
        Assert.AreEqual((true, false), (page.HasFindings, page.HasFacts));
    }

    [TestMethod]
    public async Task A_result_that_cannot_be_read_is_named_and_the_rest_are_still_opened()
    {
        AnalyzerPageViewModel page = Page();

        await page.OpenAsync(["C:/results/laptop.zip", "C:/results/broken.zip", "C:/results/LAPTOP.zip"]);

        Assert.AreEqual("Not opened: broken.zip isn't an MDE Client Analyzer result. Its root element is <report>. Select the result zip, its extracted folder, MDEClientAnalyzer.xml or mde.xml.", page.WarningText);
        Assert.AreEqual("lt-con-0087", page.Devices.Single().Host);
        Assert.AreEqual(2, read.Count, "The same file named twice is read once.");
    }

    [TestMethod]
    public async Task A_result_opened_again_takes_the_place_of_what_it_said_before()
    {
        AnalyzerPageViewModel page = Page();
        await page.OpenAsync(["C:/results/laptop.zip", "C:/results/server.zip"]);
        page.ChooseDeviceCommand.Execute(page.Devices[0]);

        IReadOnlyList<string> again = ["C:/results/laptop.zip"];
        await page.DropCommand.ExecuteAsync(again);
        await page.DropCommand.ExecuteAsync(null);

        Assert.AreEqual("lt-con-0087 web01.contoso.example", string.Join(' ', page.Devices.Select(device => device.Host)));
        Assert.AreSame(page.Devices[0], page.Device, "The device chosen stays chosen.");
        Assert.AreEqual(3, read.Count);
        page.ClearCommand.Execute(null);
        Assert.AreEqual((false, null, PageMark.None), (page.HasDevices, page.Device, page.Mark));
    }

    [TestMethod]
    public async Task Choosing_nothing_to_open_reads_nothing_and_a_copy_that_fails_says_so()
    {
        AnalyzerPageViewModel page = new(picker, _ => false, Read);
        page.Toasted += (_, note) => toasts.Add(note);

        await page.OpenCommand.ExecuteAsync(null);
        page.CopyFindingCommand.Execute(null);
        page.Add(DemoAnalyzer.Reports());
        page.ChooseCommand.Execute(page.FindingRows[0]);
        page.CopyFindingCommand.Execute(null);

        Assert.IsEmpty(read);
        Assert.IsTrue(toasts.Single().IsFailure);
    }

    [TestMethod]
    public void A_device_without_a_name_or_a_run_time_still_shows_and_a_finding_without_guidance_says_so()
    {
        AnalyzerReport bare = new("mde.xml", "macos", string.Empty, [], [new AnalyzerFinding("2", "odd", "Other", "check 2", "It\n  broke")]);
        AnalyzerDeviceViewModel device = new(bare, "mde.xml");
        AnalyzerFindingRowViewModel row = new(device.Host, bare.Findings[0]);

        Assert.AreEqual(("Unknown device", "macOS, mde.xml", string.Empty), (device.Host, device.FromText, device.RunText));
        Assert.AreEqual(("INFO", "odd", "It broke"), (row.SeverityKey, row.SeverityText, row.ResultLine));
        Assert.AreEqual("No guidance provided.", row.GuidanceText);
        Assert.AreEqual("Collected -, analyzer 1.0", new AnalyzerDeviceViewModel(bare with { AnalyzerVersion = "1.0" }, "x").RunText);
    }

    [TestMethod]
    public void The_palette_opens_results()
    {
        AnalyzerPageViewModel page = Page();

        PaletteItem item = page.PaletteActions.Single();

        Assert.AreEqual(("Open MDE Client Analyzer results", "Client analyzer", page, page.OpenCommand), (item.Name, item.Detail, item.Page, item.Action));
    }

    private AnalyzerPageViewModel Page() => new(picker, Copy, Read);

    private AnalyzerPageViewModel Demo()
    {
        AnalyzerPageViewModel page = Page();
        page.Add(DemoAnalyzer.Reports());
        return page;
    }

    private bool Copy(string text)
    {
        copied.Add(text);
        return true;
    }

    // Reads the made-up tenant's results by the file's name, as AnalyzerReader would read the files.
    private AnalyzerReport Read(string path)
    {
        read.Add(path);
        string name = Path.GetFileName(path);
        return name.ToUpperInvariant() switch
        {
            "LAPTOP.ZIP" => AnalyzerReader.Parse(Encoding.UTF8.GetBytes(DemoAnalyzer.Laptop), "lt-con-0087-MDEClientAnalyzerResult.zip"),
            "SERVER.ZIP" => AnalyzerReader.Parse(Encoding.UTF8.GetBytes(DemoAnalyzer.Server), "web01-mde_support.zip"),
            _ => AnalyzerReader.Parse("<report/>"u8.ToArray(), name),
        };
    }

    private sealed class Picker : IFilePicker
    {
        public List<string> Asked { get; } = [];

        public IReadOnlyList<string> Answer { get; set; } = [];

        public IReadOnlyList<string> PickToOpen(FilePick pick)
        {
            Asked.Add($"{pick.Title}|{pick.Kind}|{string.Join(' ', pick.Patterns)}");
            return Answer;
        }

        public string? PickFolder(string title) => throw new InvalidOperationException("The analyzer never asks for a folder.");
    }
}
