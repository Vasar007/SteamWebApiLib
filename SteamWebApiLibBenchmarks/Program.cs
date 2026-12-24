using BenchmarkDotNet.Running;
using SteamWebApiLibBenchmarks;

BenchmarkSwitcher.FromAssembly(typeof(ClientBenchmarks).Assembly).Run(args);
