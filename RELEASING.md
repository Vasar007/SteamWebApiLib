# Build and release SteamWebApiLib

Download a test package from a pull request. Only a published stable
GitHub release can send a package to NuGet.

- [Follow a build](#follow-a-build)
- [Debug a package](#debug-a-package)
- [Set up the publisher](#set-up-the-publisher)
- [Publish a stable version](#publish-a-stable-version)
- [Recover a failed upload](#recover-a-failed-upload)

## Follow a build

```mermaid
flowchart TD
    PR["Pull request to master or push to master"] --> CI["Build and test"]
    PR --> Scan["CodeQL for C#"]
    CI --> Artifact["Download .nupkg and .snupkg files"]
    Release["Published stable release"] --> Gate{"Tag at master HEAD and build passed?"}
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
| Published stable release | The [release workflow][release] checks the tag and the successful push build. It calls the build workflow again at the tag. Only the publish job can request a temporary key. |
| Tag alone, draft or prerelease | No NuGet upload. |

The build runs the offline tests without a Steam key. Each Release job
packs the library. To reproduce a failure, run the [offline tests][tests]
with the configuration from the failed job.

To try a build, download the **packages** artifact from Windows Release.
A release uses the artifact from its own run. The [inspection script][inspect]
checks the package ID, version and source commit before login. MinVer reads the version from the tag.
Keep the full Git history for local builds.

[runs]: https://github.com/Vasar007/SteamWebApiLib/actions/workflows/build.yml
[build]: .github/workflows/build.yml
[scan]: .github/workflows/codeql-analysis.yml
[release]: .github/workflows/release.yml
[inspect]: .github/scripts/release.py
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
debugger's symbol locations. The [build check](.github/scripts/VerifySymbols.cs)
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

## Publish a stable version

1. Wait for the [build][runs] to pass on the current tip of `master`.
2. Record the full commit SHA. Make sure that the new tag and the package version are free.
3. On GitHub, create a release for that commit with a new tag of the form `vMAJOR.MINOR.PATCH`.
   Include the .NET 10 requirement and any API changes in the notes.
4. Before publication, make sure that `master` still points to that commit. Publish the release.
5. Follow the [release run](https://github.com/Vasar007/SteamWebApiLib/actions/workflows/release.yml).
6. After NuGet indexes the release, restore the exact version in a clean .NET 10 application.

## Recover a failed upload

After a timeout, wait for NuGet to index the packages.
If the build and inspection passed, rerun only the failed publish job with its original artifacts.
After an upload, do not select **Re-run all jobs**. A new build can change the package contents.
The job uploads each library before its symbols. It verifies both files
separately. If only the symbols are missing, the retry sends only the
`.snupkg`. Allow time for the symbol server to index the PDB.
If the contents differ, stop and investigate. Never move a published tag or reuse a version for a different build.
