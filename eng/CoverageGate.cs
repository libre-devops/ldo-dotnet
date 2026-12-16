// Fails when the line coverage across one or more Cobertura reports is below a threshold.
// Usage: dotnet run eng/CoverageGate.cs -- <minimum percent> <report.xml>...
// The same source line can be in several reports (one per test project): it counts once, and as
// covered when any report covered it.
using System.Globalization;
using System.Xml.Linq;

if (args.Length < 2 || !double.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double minimum))
{
    Console.Error.WriteLine("usage: CoverageGate <minimum percent> <cobertura.xml>...");
    return 2;
}

Dictionary<(string File, int Line), bool> lines = [];
foreach (string path in args.Skip(1))
{
    XDocument report = XDocument.Load(path);
    foreach (XElement type in report.Descendants("class"))
    {
        string file = (string?)type.Attribute("filename") ?? string.Empty;
        foreach (XElement line in type.Descendants("line"))
        {
            (string, int) key = (file, (int)line.Attribute("number")!);
            bool hit = (long)line.Attribute("hits")! > 0;
            lines[key] = hit || lines.GetValueOrDefault(key);
        }
    }
}

if (lines.Count == 0)
{
    Console.Error.WriteLine("coverage: no lines found in the reports, so nothing was measured.");
    return 1;
}

int covered = lines.Values.Count(hit => hit);
double percent = 100.0 * covered / lines.Count;
string summary = string.Create(CultureInfo.InvariantCulture, $"coverage: {percent:F2}% of lines ({covered} of {lines.Count}), minimum {minimum:F2}%");
if (percent < minimum)
{
    Console.Error.WriteLine(summary + ": FAILED");
    return 1;
}

Console.WriteLine(summary + ": ok");
return 0;
