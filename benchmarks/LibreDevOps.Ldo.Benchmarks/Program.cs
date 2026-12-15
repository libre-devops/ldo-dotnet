using BenchmarkDotNet.Running;

namespace LibreDevOps.Ldo.Benchmarks;

/// <summary>Runs the benchmarks named on the command line.</summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        _ = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
        return 0;
    }
}
