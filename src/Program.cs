using System.IO.Compression;
using System.Text;

byte[] input = Encoding.UTF8.GetBytes(string.Concat(
    Enumerable.Repeat("order accepted\n", 128)));

using var archive = new MemoryStream();
using (var compressor = new ZstandardStream(
    archive, CompressionMode.Compress, leaveOpen: true))
{
    compressor.Write(input);
}

long compressedSize = archive.Length;
archive.Position = 0;
using var decompressor = new ZstandardStream(archive, CompressionMode.Decompress);
using var restored = new MemoryStream();
decompressor.CopyTo(restored);

if (!input.AsSpan().SequenceEqual(restored.ToArray()) || compressedSize >= input.Length)
    throw new InvalidOperationException("The Zstandard round trip failed.");

Console.WriteLine("Zstandard round trip passed.");
