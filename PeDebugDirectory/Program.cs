using System.Reflection.PortableExecutable;
using PeDebugDirectory;

// Step 1: the five builds of the same tiny library, each with one MSBuild switch changed.
var variants = new (string Name, Action Fail)[]
{
    ("Default  (no setting)", Variant.Default.Thrower.Fail),
    ("PathMap  (/src/)", Variant.PathMap.Thrower.Fail),
    ("CiBuild  (ContinuousIntegrationBuild)", Variant.CiBuild.Thrower.Fail),
    ("Embedded (DebugType=embedded)", Variant.Embedded.Thrower.Fail),
    ("NoPdb    (DebugType=none)", Variant.NoPdb.Thrower.Fail),
};

var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

// Prints paths with your home folder shown as ~ so the output is safe to paste.
string Show(string? path) => path is null ? "(none)" : path.Replace(home, "~");

foreach (var (name, fail) in variants)
{
    // Step 2: read the debug directory of the compiled DLL.
    var report = DebugDirectoryReport.Read(fail.Method.DeclaringType!.Assembly.Location);

    Console.WriteLine(name);
    Console.WriteLine($"  entries      : {string.Join(", ", report.Entries.Select(e => e.Type))}");

    foreach (var entry in report.Entries)
    {
        if (entry.Type == DebugDirectoryEntryType.CodeView)
        {
            Console.WriteLine($"  pdb path     : {Show(entry.PdbPath)}");
            Console.WriteLine($"  home folder  : {(entry.PdbPath!.StartsWith(home) ? "yes, your user name is in the DLL" : "no")}");
            Console.WriteLine($"  pdb guid/age : {entry.PdbGuid} / {entry.Age}");
        }
        else if (entry.Type == DebugDirectoryEntryType.PdbChecksum)
        {
            Console.WriteLine($"  checksum     : {entry.ChecksumAlgorithm}");
        }
        else if (entry.Type == DebugDirectoryEntryType.EmbeddedPortablePdb)
        {
            Console.WriteLine($"  embedded pdb : first source file {Show(entry.FirstSourceDocument)}");
        }
    }

    // Step 3: what each choice costs at run time: does a stack trace keep its line number?
    try
    {
        fail();
    }
    catch (InvalidOperationException ex)
    {
        var frame = ex.StackTrace!.Split(Environment.NewLine)[0].Trim();
        var at = frame.Contains(" in ") ? Show(frame[(frame.IndexOf(" in ") + 4)..]) : "no file, no line";
        Console.WriteLine($"  stack frame  : {at}");
    }

    Console.WriteLine();
}
