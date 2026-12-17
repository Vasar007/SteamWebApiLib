"""Exercise release recovery with actual build outputs and no network access."""
import io
import os
from pathlib import Path
import shutil
from subprocess import check_output
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import patch

import release


class PackageTests(unittest.TestCase):
    def setUp(self):
        folder = TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.folder = Path(folder.name)
        for file in Path("artifacts").glob("*.*nupkg"):
            shutil.copyfile(file, self.folder / file.name)
        name = release.PACKAGES[0]
        self.library, = self.folder.glob(f"{name}.*.nupkg")
        self.symbols = self.library.with_suffix(".snupkg")
        self.version = self.library.stem.removeprefix(name + ".")
        self.commit = check_output(["git", "rev-parse", "HEAD"], text=True).strip()

    def inspect(self):
        return release.inspect_packages(self.version, self.commit, self.folder)

    def test_missing_symbols(self):
        self.symbols.unlink()
        with self.assertRaisesRegex(SystemExit, "symbol package"):
            self.inspect()

    def test_wrong_package_type(self):
        shutil.copyfile(self.library, self.symbols)
        with self.assertRaisesRegex(SystemExit, "Wrong package type"):
            self.inspect()

    @patch("release.urlopen")
    def test_existing_symbols_differ(self, urlopen):
        urlopen.return_value = io.BytesIO(self.library.read_bytes())
        with self.assertRaisesRegex(SystemExit, "different contents"):
            release.published(self.symbols, self.version, release.PACKAGES[0])

    @patch.dict(os.environ, NUGET_API_KEY="test")
    @patch("release.time.sleep")
    @patch("release.subprocess.run")
    @patch("release.published")
    def test_slow_symbols_do_not_block_libraries(self, published, run, sleep):
        paths, _ = self.inspect()
        run.return_value.returncode = 0
        published.side_effect = lambda path, *_: run.called and path.suffix == ".nupkg"
        with self.assertRaisesRegex(SystemExit, "did not index"):
            release.publish(paths, self.version)
        uploads = [Path(call.args[0][3]) for call in run.call_args_list]
        expected = [self.folder / f"{name}.{self.version}.nupkg" for name in release.PACKAGES]
        self.assertEqual(uploads, [*expected, self.symbols])
        for call in run.call_args_list[:-1]:
            self.assertIn("--no-symbols", call.args[0])

    @patch.dict(os.environ, NUGET_API_KEY="test")
    @patch("release.time.sleep")
    @patch("release.subprocess.run")
    @patch("release.published")
    def test_resume_after_library_upload(self, published, run, sleep):
        paths, _ = self.inspect()
        run.return_value.returncode = 0
        published.side_effect = lambda path, *_: path != self.symbols or run.called
        release.publish(paths, self.version)
        run.assert_called_once()
        self.assertEqual(run.call_args.args[0][:4], ["dotnet", "nuget", "push", str(self.symbols)])
        self.assertNotIn("--no-symbols", run.call_args.args[0])


if __name__ == "__main__":
    unittest.main()
