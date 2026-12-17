import argparse
import hashlib
import io
import os
from pathlib import Path
import subprocess
import time
from urllib.error import HTTPError
from urllib.request import urlopen
import xml.etree.ElementTree as ET
from zipfile import ZipFile

PACKAGES = ("SteamWebApiLib",)


def inspect_packages(version, commit, folder=Path("packages")):
    paths = [
        (name, folder / f"{name}.{version}.{suffix}")
        for name in PACKAGES for suffix in ("nupkg", "snupkg")
    ]
    if set(folder.iterdir()) != {path for _, path in paths}:
        raise SystemExit("Expected one package and one symbol package for each library.")

    digest = hashlib.sha256()
    for name, path in paths:
        with ZipFile(path) as archive:
            manifest, = (item for item in archive.namelist() if item.endswith(".nuspec"))
            metadata = ET.fromstring(archive.read(manifest)).find("{*}metadata")
            if metadata.findtext("{*}id") != name or metadata.findtext("{*}version") != version:
                raise SystemExit(f"Package identity mismatch in {path}")
            repository = metadata.find("{*}repository")
            if repository is None or repository.get("commit") != commit:
                raise SystemExit(f"Wrong source commit in {path}")
            symbols = metadata.find(".//{*}packageType[@name='SymbolsPackage']") is not None
            if symbols != (path.suffix == ".snupkg"):
                raise SystemExit(f"Wrong package type in {path}")
        checksum = hashlib.sha256(path.read_bytes()).hexdigest()
        print(f"{checksum}  {path}")
        digest.update(checksum.encode())
    return paths, digest.hexdigest()


def contents(package):
    # NuGet adds a repository signature. Every other entry must match.
    with ZipFile(package) as archive:
        return sorted(
            (entry.filename, hashlib.sha256(archive.read(entry)).digest())
            for entry in archive.infolist() if entry.filename != ".signature.p7s"
        )


def published(path, version, name):
    if path.suffix == ".snupkg":
        url = f"https://www.nuget.org/api/v2/symbolpackage/{name}/{version}"
    else:
        url = f"https://api.nuget.org/v3-flatcontainer/{name}/{version}/{path.name}".lower()
    try:
        with urlopen(url, timeout=30) as response:
            remote = io.BytesIO(response.read())
    except HTTPError as error:
        if error.code == 404:
            return False
        raise

    if contents(path) != contents(remote):
        raise SystemExit(f"NuGet already has different contents for {path.name}")
    return True


def publish(paths, version):
    # Check every existing version before writing anything. A retry can repair
    # a missing symbol upload without resending the main package.
    missing = [(name, path) for name, path in paths if not published(path, version, name)]
    for name, path in missing:
        options = ["--no-symbols"] if path.suffix == ".nupkg" else []
        result = subprocess.run([
            "dotnet", "nuget", "push", str(path),
            *options,
            "--source", "https://api.nuget.org/v3/index.json",
            "--api-key", os.environ["NUGET_API_KEY"],
        ])
        if result.returncode:
            raise SystemExit(f"Push failed for {path.name}. Wait for indexing and inspect NuGet before a retry.")
        for _ in range(30):
            time.sleep(10)
            try:
                if published(path, version, name):
                    break
            except HTTPError as error:
                if error.code < 500 and error.code != 429:
                    raise
            except OSError:
                # Retry only the read after a successful push.
                continue
        else:
            raise SystemExit(f"NuGet did not index {path.name}. Retry the publish job later.")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--publish", action="store_true")
    args = parser.parse_args()
    version = os.environ["GITHUB_REF_NAME"].removeprefix("v")
    commit = os.environ["GITHUB_SHA"]
    print(f"Release {version} from {commit}")
    paths, digest = inspect_packages(version, commit)
    if args.publish:
        if digest != os.environ["PACKAGE_DIGEST"]:
            raise SystemExit("Package files changed after inspection.")
        publish(paths, version)
    elif "GITHUB_OUTPUT" in os.environ:
        with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as output:
            print(f"digest={digest}", file=output)


if __name__ == "__main__":
    main()
