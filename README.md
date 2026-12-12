# .NET 11 Zstandard Compression with ZstandardStream

Zstandard is available alongside the other compression streams in `System.IO.Compression`. The example compresses a repetitive log payload and verifies the bytes after decompression.

Dispose the compression stream before reading back the payload so it can finish the frame. `leaveOpen: true` keeps the underlying stream available for the read. Real compression ratios depend on your data and settings.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project src
```

Expected output

```text
Zstandard round trip passed.
```

The sample also checks that this repetitive payload is smaller when compressed. In an application, give the compressor a destination stream suited to where the compressed data will be stored.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/libraries#zstandard-compression)
