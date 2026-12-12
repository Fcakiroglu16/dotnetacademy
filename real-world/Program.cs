using System.IO.Compression;
using System.Security.Cryptography;

DirectoryInfo working = Directory.CreateTempSubdirectory("dotnet11-audit-");
try
{
    string sourcePath = Path.Combine(working.FullName, "audit.log");
    string archivePath = Path.Combine(working.FullName, "audit.log.zst");
    await File.WriteAllLinesAsync(sourcePath, Enumerable.Range(1, 120)
        .Select(id => FormattableString.Invariant($"{id:D3} status=accepted warehouse=IST")));

    await ArchiveAsync(sourcePath, archivePath);

    await using var source = File.OpenRead(sourcePath);
    await using var archive = File.OpenRead(archivePath);
    using var restored = new ZstandardStream(archive, CompressionMode.Decompress);
    byte[] originalHash = await SHA256.HashDataAsync(source);
    byte[] restoredHash = await SHA256.HashDataAsync(restored);
    if (!originalHash.AsSpan().SequenceEqual(restoredHash) || archive.Length >= source.Length)
        throw new InvalidOperationException("The archived audit file failed verification.");

    Console.WriteLine("Audit entries: 120");
    Console.WriteLine("Zstandard archive checksum verified.");
}
finally
{
    working.Delete(recursive: true);
}

static async Task ArchiveAsync(string sourcePath, string archivePath)
{
    await using var source = File.OpenRead(sourcePath);
    await using var archive = File.Create(archivePath);
    await using var compressor = new ZstandardStream(archive, CompressionMode.Compress);
    await source.CopyToAsync(compressor);
}
