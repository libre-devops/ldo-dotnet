using Kusto.Language;
using Kusto.Language.Symbols;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Kql;

/// <summary>
/// Checks a query with Kusto.Language, Microsoft's own parser for KQL, built into the app from its
/// Apache 2.0 source (external/Kusto.Language). It runs in the app and calls nothing.
/// </summary>
/// <remarks>
/// What the parser says about the text itself (a string never closed, an operator with nothing
/// after it) is an error: the query cannot run. What it says from the tables (a column it does
/// not know, the wrong type) is a warning, since it rests on the app's copy of Defender's tables,
/// and Defender, which has the last word, may have moved on from it.
/// </remarks>
public static class KustoCheck
{
    /// <summary>Defender's tables and its own hunting functions, made once.</summary>
    private static readonly Lazy<GlobalState> Defender = new(() => Globals(DefenderTables.All));

    /// <summary>Checks a query for Defender XDR's advanced hunting: its text, then its tables, columns and types.</summary>
    /// <param name="query">The query's text.</param>
    /// <returns>What was found, in the order it appears. Empty when nothing is wrong.</returns>
    public static IReadOnlyList<KqlFinding> InDefender(string query) => Check(query, Defender.Value);

    /// <summary>Checks a query's text alone, for a workspace whose tables the app does not know.</summary>
    /// <param name="query">The query's text.</param>
    /// <returns>What was found, in the order it appears. Empty when nothing is wrong.</returns>
    public static IReadOnlyList<KqlFinding> Syntax(string query) => Check(query, null);

    /// <summary>A database of the tables given and Defender's hunting functions, for the parser to check names against.</summary>
    /// <param name="tables">The tables.</param>
    /// <returns>The parser's view of them.</returns>
    internal static GlobalState Globals(IReadOnlyList<HuntingTable> tables)
    {
        IEnumerable<Symbol> members = tables
            .Select(table => (Symbol)new TableSymbol(table.Name, table.Columns.Select(column => new ColumnSymbol(column.Name, ScalarTypes.GetSymbol(column.Type)))))
            .Concat(Functions);
        return GlobalState.Default.WithDatabase(new DatabaseSymbol("defender", members));
    }

    // Defender's own functions, as its advanced hunting reference gives them (learn.microsoft.com,
    // defender-xdr/advanced-hunting-*-function, read on 17 Dec 2026). Three take the rows piped in
    // through invoke. The reference types AssignedIPAddresses' ConnectedNetworks as int but says it
    // holds a JSON array, so it is dynamic here; FileProfile adds its columns to the rows it is given.
    private static readonly FunctionSymbol[] Functions =
    [
        new("AssignedIPAddresses", "(x:string, y:datetime=datetime(null))", "{ datatable(Timestamp:datetime, IPAddress:string, IPType:string, NetworkAdapterType:int, ConnectedNetworks:dynamic)[] }"),
        new("DeviceFromIP", "(T:(*), x:string='', y:datetime=datetime(null))", "{ datatable(IP:string, DeviceId:string)[] }"),
        new("SeenBy", "(T:(*), x:dynamic=dynamic(null))", "{ datatable(DeviceId:string)[] }"),
        new(
            "FileProfile",
            "(T:(*), x:string='SHA1', y:long=100)",
            "{ T | extend SHA1='', SHA256='', MD5='', FileSize=int(null), GlobalPrevalence=int(null), GlobalFirstSeen=datetime(null), GlobalLastSeen=datetime(null), Signer='', Issuer='', SignerHash='', IsCertificateValid=bool(null), IsRootSignerMicrosoft=bool(null), SignatureState='', IsExecutable=bool(null), ThreatName='', Publisher='', SoftwareName='', ProfileAvailability='' }"),
    ];

    private static List<KqlFinding> Check(string query, GlobalState? tables)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (KqlTokenizer.Tokenize(query).All(token => token.Kind == KqlTokenKind.Comment))
        {
            return [new KqlFinding(KqlSeverity.Error, 1, 1, 0, 0, CloudTexts.KqlEmpty.With())];
        }

        // The text first: with it broken, what the tables would say is noise.
        List<KqlFinding> broken = Findings(query, KustoCode.Parse(query).GetDiagnostics(), KqlSeverity.Error);
        return broken.Count > 0 || tables is null
            ? broken
            : Findings(query, KustoCode.ParseAndAnalyze(query, tables).GetDiagnostics(), KqlSeverity.Warning);
    }

    // The parser's suggestions (a faster way to write the same) are left out: they are not wrong.
    private static List<KqlFinding> Findings(string query, IReadOnlyList<Diagnostic> said, KqlSeverity severity) =>
        [.. said
            .Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning)
            .Select(diagnostic => KqlFinding.At(
                query,
                severity,
                diagnostic.HasLocation ? Math.Min(diagnostic.Start, query.Length) : 0,
                diagnostic.HasLocation ? diagnostic.Length : 0,
                CloudTexts.KqlKusto.With(new TextValue("message", diagnostic.Message), new TextValue("code", diagnostic.Code))))
            .OrderBy(finding => finding.Start)];
}
