# Build and release SteamWebApiLib

Download a test package from a pull request. Only a published GitHub release
can send a package to NuGet. Stable releases and prereleases use the same workflow.

- [Follow a build](#follow-a-build)
- [Debug a package](#debug-a-package)
- [Set up the publisher](#set-up-the-publisher)
- [Publish a version](#publish-a-version)
- [Recover a failed upload](#recover-a-failed-upload)

## Follow a build

```mermaid
flowchart TD
    PR["Pull request to master or push to master"] --> CI["Build and test"]
    PR --> Scan["CodeQL for C#"]
    CI --> Artifact["Download .nupkg and .snupkg files"]
    Release["Published release or prerelease"] --> Gate{"Tag at master HEAD and build passed?"}
    Gate -->|No| Stop["Stop before login"]
    Gate -->|Yes| Rebuild["Build and test the tag"]
    Rebuild --> Inspect{"Package and symbols valid?"}
    Inspect -->|No| Stop
    Inspect -->|Yes| Login["NuGet login via OpenID Connect"]
    Login --> Upload["Push SteamWebApiLib if missing"]
```

| Event | Where to look |
| --- | --- |
| Pull request or push to `master` | Open the [Build run][runs] for the commit. The [build workflow][build] runs Debug and Release on Windows and Linux. [CodeQL][scan] runs separately. |
| Published release or prerelease | The [release workflow][release] requires a matching tag and a successful push build. It builds the tag again. Only the publish job can request a temporary key. |
| Tag push or unpublished draft | No NuGet upload. |

The build runs the offline tests without a Steam key. Each Release job
packs the library. To reproduce a failure, run the [offline tests][tests]
in the same build mode as the failed job.

To try a build, download the **packages** artifact from Windows Release.
A release uses the artifact from its own run. The [inspection script][inspect]
checks the package ID, version and source commit before login. MinVer reads the version from the tag.
Keep the full Git history for local builds.

`dotnet pack` compares the public API with the package version in `PackageValidationBaselineVersion`
of the library project. It fails if a public member is gone or has another signature. It does not notice every change that breaks
a build, for example a removed default value of a parameter. After a release, set the property
to the published version.

Each build compiles the [benchmarks](SteamWebApiLib.Benchmarks/ClientBenchmarks.cs) but does not run them,
because a shared runner gives no stable times. To measure a change, run them on a quiet computer
before and after it.

```sh
dotnet run -c Release --project SteamWebApiLib.Benchmarks -- --filter "*"
```

The [local action][tools] pins [Vtilities][guide] to one commit for every job.
Review changes to the pin in a pull request. Run the offline tests and compare the build artifacts before a pin update.

[runs]: https://github.com/Vasar007/SteamWebApiLib/actions/workflows/build.yml
[build]: .github/workflows/build.yml
[scan]: .github/workflows/codeql-analysis.yml
[release]: .github/workflows/release.yml
[tools]: .github/actions/nuget-tools/action.yml
[guide]: https://github.com/Vasar007/Vtilities/blob/e216df01c70068176bd4edb887c7368a2a094d28/Docs/Vtilities%20-%20NuGet.md
[inspect]: https://github.com/Vasar007/Vtilities/blob/e216df01c70068176bd4edb887c7368a2a094d28/Sources/NuGet/release.py
[symbols]: https://github.com/Vasar007/Vtilities/blob/e216df01c70068176bd4edb887c7368a2a094d28/Sources/NuGet/VerifySymbols.cs
[tests]: README.md#run-the-offline-tests

## Debug a package

Each Release build produces two files per package ID. Install the
`.nupkg` as usual. The matching `.snupkg` holds the portable PDB.
The library DLL contains no embedded PDB.

1. In Visual Studio, open **Tools → Options → Debugging → Symbols**.
   Add the [NuGet symbol server](https://learn.microsoft.com/nuget/create-packages/symbol-packages-snupkg#nugetorg-symbol-server)
   at `https://symbols.nuget.org/download/symbols`.
2. Under **Debugging → General**, enable Source Link and clear
   **Enable Just My Code**. Step into a client method.
   Source Link opens the file at the commit that produced the DLL.
3. If the debugger skips the call, open **Debug → Windows → Modules**.
   Check the symbol load information for `SteamWebApiLib.dll`.
   Release optimizations can remove local variables or inline a method.

For an unpublished build, extract `lib/net10.0` from the matching
`.snupkg` in the same artifact. Add that local PDB directory to the
debugger's symbol locations. The [shared verifier][symbols]
compares the DLL, PDB and tracked sources with the Git commit.

## Set up the publisher

1. Restrict creation, updates and deletion of tags that match `v*` to trusted maintainers.
2. In GitHub, open Settings and then Environments. Create the `nuget` environment.
3. Allow only tags that match `v*` to deploy to this environment.
4. Add an environment secret named `NUGET_USER` with the NuGet profile name of the publisher.
5. On nuget.org, open [Trusted Publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing).
   Use an account that can publish `SteamWebApiLib`.
6. Create a policy for owner `Vasar007`, repository `SteamWebApiLib`, workflow file `release.yml` and environment `nuget`.
   Enter the file name without its directory. If the policy expires before first use, restart the activation window.

The publish job obtains a temporary key from NuGet through OpenID Connect.
Keep permanent keys out of GitHub and the repository.

## Publish a version

1. Wait for the [build][runs] to pass on the current tip of `master`.
2. Record the full commit SHA. Make sure that the new tag and the package version are free.
3. Create a GitHub release for that commit with a new tag.
   For a stable version, use `vMAJOR.MINOR.PATCH` and leave the prerelease option off.
   For a prerelease, add a SemVer suffix such as `-beta.2` or `-rc.1` and select **Set as a pre-release**.
   Include the .NET 10 requirement and any API changes in the notes.
4. Before publication, make sure that `master` still points to that commit. Publish the release.
5. Follow the [release run](https://github.com/Vasar007/SteamWebApiLib/actions/workflows/release.yml).
6. After NuGet indexes the release, restore the exact version in a clean .NET 10 application.

Use one version tag per commit. For promotion to stable, use a new commit with a successful build.
Keep the exact case of the suffix and omit `+metadata`. The [version rules][guide] reject aliases.
Publishing a draft triggers the workflow for either release type.

## Recover a failed upload

The workflow sends the library before its separate symbol package.
NuGet can accept an upload before the index returns it. The tool waits up to 15 minutes per group.
Each publish attempt saves its upload history in a `nuget-publish-N` artifact.

1. If publication fails, keep the original packages and journals. Wait for indexing.
2. Rerun only the failed `publish` job in the same run. It restores the journal and gets a fresh key.
   It compares the archives and sends only missing files without a prior attempt.
   Do not select **Re-run all jobs** after an upload. A rebuild can change the packages.
   GitHub must report the upload step as skipped or the entire job as skipped with an empty step list.
   See [journal recovery][guide].
3. If contents differ or the journal cannot establish the previous state, stop and investigate.
   Never edit the journal, rebuild a partial release, move a published tag or start a new run to bypass the journal.
