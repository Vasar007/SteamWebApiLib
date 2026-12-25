# Release SteamWebApiLib

Only a published GitHub release can send a package to NuGet. Stable releases and prereleases use the same workflow.

- [Follow a build](#follow-a-build)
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

A release uses the packages from its own run. The [inspection script][inspect]
checks the package ID, version and source commit before login. MinVer reads the version from the tag.
[Build and test](SteamWebApiLib%20-%20Build%20and%20Test.md) explains the local commands and the packages of a pull request.

The [local action][tools] pins [Vtilities][guide] to one commit for every job.
Review changes to the pin in a pull request. Run the tests and compare the build artifacts before a pin update.

[runs]: https://github.com/Vasar007/SteamWebApiLib/actions/workflows/build.yml
[build]: ../.github/workflows/build.yml
[scan]: ../.github/workflows/codeql-analysis.yml
[release]: ../.github/workflows/release.yml
[tools]: ../.github/actions/nuget-tools/action.yml
[guide]: https://github.com/Vasar007/Vtilities/blob/e216df01c70068176bd4edb887c7368a2a094d28/Docs/Vtilities%20-%20NuGet.md
[project]: ../SteamWebApiLib/SteamWebApiLib.csproj
[inspect]: https://github.com/Vasar007/Vtilities/blob/e216df01c70068176bd4edb887c7368a2a094d28/Sources/NuGet/release.py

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
7. After a stable release, open a pull request that sets `PackageValidationBaselineVersion` of the [library project][project] to the published version.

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
