using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace PeDebugDirectory;

// One entry of the PE debug directory, with the payload decoded where it matters.
public sealed record DebugEntry(
    DebugDirectoryEntryType Type,
    string? PdbPath = null,
    Guid? PdbGuid = null,
    int? Age = null,
    string? ChecksumAlgorithm = null,
    string? FirstSourceDocument = null);

public sealed record DebugDirectoryReport(string AssemblyPath, IReadOnlyList<DebugEntry> Entries)
{
    public static DebugDirectoryReport Read(string assemblyPath)
    {
        using var stream = File.OpenRead(assemblyPath);
        using var pe = new PEReader(stream);

        var entries = new List<DebugEntry>();
        foreach (var entry in pe.ReadDebugDirectory())
        {
            entries.Add(entry.Type switch
            {
                // RSDS record: the PDB path, its GUID and age, written into the DLL.
                DebugDirectoryEntryType.CodeView => FromCodeView(pe.ReadCodeViewDebugDirectoryData(entry)),

                // Hash of the PDB content: another fingerprint of the exact build.
                DebugDirectoryEntryType.PdbChecksum => new DebugEntry(
                    entry.Type, ChecksumAlgorithm: pe.ReadPdbChecksumDebugDirectoryData(entry).AlgorithmName),

                // The whole Portable PDB, compressed into the DLL itself.
                DebugDirectoryEntryType.EmbeddedPortablePdb => FromEmbeddedPdb(pe, entry),

                _ => new DebugEntry(entry.Type)
            });
        }

        return new DebugDirectoryReport(assemblyPath, entries);
    }

    public string? PdbPath => Entries.FirstOrDefault(e => e.Type == DebugDirectoryEntryType.CodeView)?.PdbPath;

    public bool Has(DebugDirectoryEntryType type) => Entries.Any(e => e.Type == type);

    private static DebugEntry FromCodeView(CodeViewDebugDirectoryData data) =>
        new(DebugDirectoryEntryType.CodeView, data.Path, data.Guid, data.Age);

    private static DebugEntry FromEmbeddedPdb(PEReader pe, DebugDirectoryEntry entry)
    {
        using var provider = pe.ReadEmbeddedPortablePdbDebugDirectoryData(entry);
        var pdb = provider.GetMetadataReader();
        var first = pdb.Documents.Select(h => pdb.GetString(pdb.GetDocument(h).Name)).FirstOrDefault();
        return new DebugEntry(entry.Type, FirstSourceDocument: first);
    }
}
