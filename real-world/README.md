# Archive a nightly audit file and verify its checksum

A nightly job archives a text file with Zstandard, then verifies the artifact by decompressing it and comparing SHA-256 checksums. The executable uses temporary files to exercise the file-stream lifecycle end to end.

The verifier hashes the decompressed stream directly, so it does not need a second uncompressed copy on disk. The program checks the restored checksum and confirms the archive is smaller for this specific audit fixture.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world
```

```text
Audit entries: 120
Zstandard archive checksum verified.
```
