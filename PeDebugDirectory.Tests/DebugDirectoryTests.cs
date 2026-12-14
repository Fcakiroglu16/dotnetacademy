using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace PeDebugDirectory.Tests;

public class DebugDirectoryTests
{
    private static DebugDirectoryReport ReportFor(Type type) => DebugDirectoryReport.Read(type.Assembly.Location);

    // The frame of the method that threw, without the test framework's frames below it.
    private static string TopFrameOf(Action fail)
    {
        var ex = Assert.Throws<InvalidOperationException>(fail);
        return ex.StackTrace!.Split(Environment.NewLine)[0];
    }

    [Fact]
    public void Default_build_writes_the_absolute_pdb_path_into_the_dll()
    {
        var report = ReportFor(typeof(Variant.Default.Thrower));

        Assert.True(Path.IsPathRooted(report.PdbPath));
        Assert.Contains(Path.Combine("Variants", "Variant.Default", "obj"), report.PdbPath);
        Assert.True(report.Has(DebugDirectoryEntryType.PdbChecksum));
        Assert.True(report.Has(DebugDirectoryEntryType.Reproducible));
    }

    [Fact]
    public void The_guid_in_the_dll_is_the_identity_of_the_pdb_next_to_it()
    {
        var dll = typeof(Variant.Default.Thrower).Assembly.Location;
        var codeView = DebugDirectoryReport.Read(dll).Entries.Single(e => e.Type == DebugDirectoryEntryType.CodeView);

        using var pdbStream = File.OpenRead(Path.ChangeExtension(dll, ".pdb"));
        using var provider = MetadataReaderProvider.FromPortablePdbStream(pdbStream);
        var pdbId = provider.GetMetadataReader().DebugMetadataHeader!.Id;

        // The first 16 bytes of a Portable PDB id are the GUID the DLL carries.
        Assert.Equal(codeView.PdbGuid, new Guid(pdbId.AsSpan(0, 16)));
    }

    [Fact]
    public void PathMap_hides_the_folder_but_keeps_line_numbers()
    {
        var report = ReportFor(typeof(Variant.PathMap.Thrower));

        Assert.StartsWith("/src/", report.PdbPath);
        Assert.DoesNotContain("Variant.PathMap/obj", report.PdbPath);
        Assert.Contains("/src/Thrower.cs:line 6", TopFrameOf(Variant.PathMap.Thrower.Fail));
    }

    [Fact]
    public void ContinuousIntegrationBuild_maps_the_repository_root_to_underscore()
    {
        var report = ReportFor(typeof(Variant.CiBuild.Thrower));

        Assert.StartsWith("/_/", report.PdbPath);
        Assert.Contains("/_/Variants/Variant.CiBuild/Thrower.cs:line 6", TopFrameOf(Variant.CiBuild.Thrower.Fail));
    }

    [Fact]
    public void Embedded_pdb_ships_the_source_paths_inside_the_dll()
    {
        var report = ReportFor(typeof(Variant.Embedded.Thrower));
        var embedded = report.Entries.Single(e => e.Type == DebugDirectoryEntryType.EmbeddedPortablePdb);

        Assert.Equal("Variant.Embedded.pdb", report.PdbPath);
        Assert.True(Path.IsPathRooted(embedded.FirstSourceDocument));
        Assert.EndsWith(Path.Combine("Variant.Embedded", "Thrower.cs"), embedded.FirstSourceDocument);
    }

    [Fact]
    public void DebugType_none_removes_the_record_and_the_line_numbers()
    {
        var report = ReportFor(typeof(Variant.NoPdb.Thrower));

        Assert.False(report.Has(DebugDirectoryEntryType.CodeView));
        Assert.False(report.Has(DebugDirectoryEntryType.PdbChecksum));
        Assert.Null(report.PdbPath);
        Assert.DoesNotContain(":line", TopFrameOf(Variant.NoPdb.Thrower.Fail));
    }
}
