using System.Diagnostics;
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

var folder = args.Single();
var commit = Git("rev-parse", "HEAD").Single();
var repository = Environment.GetEnvironmentVariable("GITHUB_REPOSITORY") ?? "Vasar007/SteamWebApiLib";
var tracked = Git("ls-tree", "-r", "HEAD").ToDictionary(line => line.Split('\t')[1],
    line => line.Split('\t')[0].Split(' ')[2]);
var sourceLink = new Guid("cc110556-a091-4d38-9fec-25ab9a351a6a");
var embeddedSource = new Guid("0e8a571b-6926-466e-b4ad-8ab04611f5fe");
var sha256 = new Guid("8829d00f-11b8-4213-878b-770e8597ac16");
var packages = Directory.GetFiles(folder, "*.nupkg");
if (packages.Length == 0 || Directory.GetFiles(folder, "*.snupkg").Length != packages.Length)
    throw new InvalidDataException("Expected one symbol package per library.");

foreach (var path in packages)
{
    using var package = ZipFile.OpenRead(path);
    using var symbols = ZipFile.OpenRead(Path.ChangeExtension(path, ".snupkg"));
    var dll = package.Entries.Single(entry => entry.Name.EndsWith(".dll"));
    var pdb = symbols.Entries.Single(entry => entry.Name.EndsWith(".pdb"));
    if (pdb.FullName != Path.ChangeExtension(dll.FullName, ".pdb") ||
        package.Entries.Any(entry => entry.Name.EndsWith(".pdb")))
        throw new InvalidDataException($"Unexpected symbol layout for {dll.Name}");

    using var pe = new PEReader(Read(dll));
    var entries = pe.ReadDebugDirectory();
    if (entries.Any(e => e.Type == DebugDirectoryEntryType.EmbeddedPortablePdb))
        throw new InvalidDataException($"Embedded PDB in {dll.Name}");

    var codeView = entries.Single(e => e.Type == DebugDirectoryEntryType.CodeView);
    var identity = new BlobContentId(pe.ReadCodeViewDebugDirectoryData(codeView).Guid, codeView.Stamp);
    using var stream = Read(pdb);
    using var provider = MetadataReaderProvider.FromPortablePdbStream(stream);
    var reader = provider.GetMetadataReader();
    if (new BlobContentId(reader.DebugMetadataHeader!.Id) != identity)
        throw new InvalidDataException($"The PDB does not match {dll.Name}");

    // The compiler hashes a deterministic PDB before it writes the content ID.
    var checksum = pe.ReadPdbChecksumDebugDirectoryData(
        entries.Single(e => e.Type == DebugDirectoryEntryType.PdbChecksum));
    var content = stream.ToArray();
    Array.Clear(content, reader.DebugMetadataHeader.IdStartOffset, reader.DebugMetadataHeader.Id.Length);
    if (checksum.AlgorithmName != "SHA256" || !SHA256.HashData(content).SequenceEqual(checksum.Checksum))
        throw new InvalidDataException($"Wrong PDB checksum for {dll.Name}");

    var link = reader.CustomDebugInformation.Select(reader.GetCustomDebugInformation)
        .Single(info => reader.GetGuid(info.Kind) == sourceLink);
    using var json = JsonDocument.Parse(reader.GetBlobBytes(link.Value));
    var url = json.RootElement.GetProperty("documents").GetProperty("/_/*").GetString();
    if (!string.Equals(url, $"https://raw.githubusercontent.com/{repository}/{commit}/*",
            StringComparison.OrdinalIgnoreCase))
        throw new InvalidDataException($"Wrong Source Link mapping in {pdb.Name}: {url}");

    int count = 0;
    foreach (var handle in reader.Documents)
    {
        var document = reader.GetDocument(handle);
        var name = reader.GetString(document.Name).Replace('\\', '/').Replace("//", "/");
        if (reader.GetCustomDebugInformation(handle)
            .Any(h => reader.GetGuid(reader.GetCustomDebugInformation(h).Kind) == embeddedSource))
            continue; // Generated sources travel in the PDB.
        if (!name.StartsWith("/_/") || !tracked.TryGetValue(name[3..], out var blob))
            throw new InvalidDataException($"Source unavailable at {commit}: {name}");

        var bytes = File.ReadAllBytes(name[3..]);
        var header = Encoding.ASCII.GetBytes($"blob {bytes.Length}\0");
        var gitHash = Convert.ToHexStringLower(SHA1.HashData([.. header, .. bytes]));
        if (blob != gitHash || reader.GetGuid(document.HashAlgorithm) != sha256 ||
            !SHA256.HashData(bytes).SequenceEqual(reader.GetBlobBytes(document.Hash)))
            throw new InvalidDataException($"Source checksum mismatch: {name}");
        count++;
    }
    if (count == 0)
        throw new InvalidDataException($"No tracked sources in {pdb.Name}");
    Console.WriteLine($"{dll.Name}: portable PDB matches, {count} tracked sources at {commit}");
}

static MemoryStream Read(ZipArchiveEntry entry)
{
    using var input = entry.Open();
    var stream = new MemoryStream();
    input.CopyTo(stream);
    stream.Position = 0;
    return stream;
}

static string[] Git(params string[] args)
{
    var start = new ProcessStartInfo("git") { RedirectStandardOutput = true };
    foreach (var arg in args) start.ArgumentList.Add(arg);
    using var process = Process.Start(start)!;
    var output = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    if (process.ExitCode != 0) throw new InvalidOperationException("Git failed.");
    return output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
}
