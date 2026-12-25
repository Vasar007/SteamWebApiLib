# Build and test SteamWebApiLib

Install the .NET 10 SDK. Clone the repository with its full history, because the build reads the package version from the Git tags.

- [Run the tests](#run-the-tests)
- [Run the tests against Steam](#run-the-tests-against-steam)
- [Run the console sample](#run-the-console-sample)
- [Propose a change](#propose-a-change)
- [Create a package](#create-a-package)
- [Measure a change](#measure-a-change)
- [Debug a package](#debug-a-package)

## Run the tests

The [tests][tests] use local responses. They need no network access to Steam and no key. Run this command from the root of the repository.

```sh
dotnet test SteamWebApiLib.sln -c Release
```

The same command skips the integration tests, because they call Steam.

## Run the tests against Steam

The [integration tests][live] send real requests to Steam. Run them after a change of a request or a model, or to find out whether Steam changed something.
They run only if `STEAM_LIVE_TESTS` is `1`. The build workflow never sets it.

```sh
STEAM_LIVE_TESTS=1 dotnet test SteamWebApiLib.IntegrationTests -c Release --logger "console;verbosity=normal"
```

In PowerShell:

```powershell
$env:STEAM_LIVE_TESTS = '1'
dotnet test SteamWebApiLib.IntegrationTests -c Release --logger "console;verbosity=normal"
Remove-Item Env:STEAM_LIVE_TESTS
```

The two tests that load the catalog also need a [Steam Web API key](SteamWebApiLib%20-%20Catalog.md#set-the-key) in `STEAM_WEB_API_KEY`. Without a key they are skipped.
The run takes one or two minutes, because the tests pause between requests. The output shows the number of requests.
Wait a few minutes before you repeat the run, because Steam answers too many requests with HTTP 429.

## Run the console sample

The [sample][sample] calls the live store.

```sh
dotnet run --project SteamWebApiLib.ConsoleApp
```

If the environment variable `STEAM_WEB_API_KEY` has a key, the sample also loads the [catalog](SteamWebApiLib%20-%20Catalog.md).

To use unreleased code in your own application, add a reference to the [library project][project].

## Propose a change

Open an issue first. Start a branch from `master` and open a pull request to `master`.
For a change of a request or a response, read [where Steam documents its services](SteamWebApiLib%20-%20Steam%20API.md) first.
The [build workflow][build] runs the tests in Debug and Release on Windows and Linux. It also checks the format of the code.

```sh
dotnet format whitespace SteamWebApiLib.sln --verify-no-changes
dotnet format style SteamWebApiLib.sln --severity warn --verify-no-changes
```

If a job fails, run the tests in the same build mode as that job.
To try the package of a pull request, open its [build run][runs] and download the `packages` artifact.

## Create a package

```sh
dotnet pack SteamWebApiLib/SteamWebApiLib.csproj -c Release -o artifacts
```

The command compares the public API with the package version in `PackageValidationBaselineVersion` of the library project.
It fails if a public member is gone or has another signature.
It does not find every change that breaks a build of a caller, for example a removed default value of a parameter.

## Measure a change

The [benchmarks][benchmarks] measure the client with generated responses and without a network. Each build compiles them but does not run them, because a shared runner gives no stable times.
Run them on a quiet computer before and after your change.

```sh
dotnet run -c Release --project SteamWebApiLib.Benchmarks -- --filter "*"
```

The wiki has the [performance studies][studies].

## Debug a package

The pack command produces two files. The `.nupkg` holds the library. The matching `.snupkg` holds the portable PDB, the file that connects the library with its source code.

1. In Visual Studio, open **Tools → Options → Debugging → Symbols**.
   Add the [NuGet symbol server](https://learn.microsoft.com/nuget/create-packages/symbol-packages-snupkg#nugetorg-symbol-server)
   at `https://symbols.nuget.org/download/symbols`.
2. Under **Debugging → General**, enable Source Link and clear
   **Enable Just My Code**. Step into a client method.
   Source Link opens the file at the commit that produced the DLL.
3. If the debugger skips the call, open **Debug → Windows → Modules**.
   Read the symbol load information for `SteamWebApiLib.dll`.
   Release optimizations can remove local variables or inline a method.

For an unpublished build, extract `lib/net10.0` from the matching `.snupkg` in the same artifact.
Add that local PDB directory to the symbol locations of the debugger.
The [shared verifier][symbols] compares the DLL, the PDB and the tracked sources with the Git commit.

[tests]: ../SteamWebApiLib.Tests/SteamWebApiLib.Tests.csproj
[live]: ../SteamWebApiLib.IntegrationTests/SteamWebApiLib.IntegrationTests.csproj
[sample]: ../SteamWebApiLib.ConsoleApp/Program.cs
[project]: ../SteamWebApiLib/SteamWebApiLib.csproj
[build]: ../.github/workflows/build.yml
[runs]: https://github.com/Vasar007/SteamWebApiLib/actions/workflows/build.yml
[benchmarks]: ../SteamWebApiLib.Benchmarks/ClientBenchmarks.cs
[studies]: https://github.com/Vasar007/SteamWebApiLib/wiki/Performance-Optimization-and-Bug-Hunting
[symbols]: https://github.com/Vasar007/Vtilities/blob/e216df01c70068176bd4edb887c7368a2a094d28/Sources/NuGet/VerifySymbols.cs
