# Release SteamWebApiLib to NuGet

Only a published stable GitHub release starts publication.
Pull requests, pushes, drafts, prereleases and tags alone cannot upload packages.
MinVer reads the version from the tag. Keep the full Git history for local builds.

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

1. Wait for the [build](.github/workflows/build.yml) to pass on the current tip of `master`.
2. Record the full commit SHA. Make sure that the new tag and the package version are free.
3. On GitHub, create a release for that commit with a new tag of the form `vMAJOR.MINOR.PATCH`.
   Include the .NET 10 requirement and any API changes in the notes.
4. Before publication, make sure that `master` still points to that commit. Publish the release.
5. Follow the [release workflow](.github/workflows/release.yml).
   It builds the tag, runs tests and inspects the package metadata before login.
6. After NuGet indexes the release, restore the exact version in a clean .NET 10 application.

## Recover a failed upload

After a timeout, wait for NuGet to index the packages.
If the build and inspection passed, rerun only the failed publish job with its original artifacts.
After an upload, do not select **Re-run all jobs**. A new build can change the package contents.
The job compares existing package contents and skips matching uploads.
If the contents differ, stop and investigate. Never move a published tag or reuse a version for a different build.
