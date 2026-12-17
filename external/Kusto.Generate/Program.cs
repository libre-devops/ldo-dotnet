// Writes the files Microsoft's T4 templates in src/Kusto.Language/**/CodeGen/*.tt write, by the
// same calls the templates make, into the folder given.
using System;
using System.IO;
using System.Text;
using Kusto.Language.Generator;
using Kusto.Language.Generators;

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: Kusto.Generate <folder to write the generated C# into>");
    return 2;
}

string folder = args[0];
Directory.CreateDirectory(folder);
Write("GeneratedSyntaxNodes.cs", SyntaxNodeGenerator.Generate(SyntaxNodeInfos.All, SyntaxNodeInfos.KnownTypes));
foreach ((string name, Type infos) in new (string, Type)[]
{
    ("AriaBridge", typeof(AriaBridgeCommandInfos)),
    ("ClusterManager", typeof(ClusterManagerCommandInfos)),
    ("DataManager", typeof(DataManagerCommandInfos)),
    ("Engine", typeof(EngineCommandInfos)),
})
{
    Write($"{name}Commands.cs", new CommandGenerator().GenerateSymbols($"{name}Commands", infos));
    Write($"{name}CommandGrammar.cs", new CommandGenerator().GenerateParser($"{name}CommandGrammar", infos));
}

return 0;

// Written only when it changes, so the compile after it can be skipped.
void Write(string file, string text)
{
    string path = Path.Join(folder, file);
    if (!File.Exists(path) || File.ReadAllText(path) != text)
    {
        File.WriteAllText(path, text, new UTF8Encoding(false));
    }
}
