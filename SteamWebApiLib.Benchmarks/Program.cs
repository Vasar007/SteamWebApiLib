using BenchmarkDotNet.Running;
using SteamWebApiLib.Benchmarks;

BenchmarkSwitcher.FromAssembly(typeof(ClientBenchmarks).Assembly).Run(args);
