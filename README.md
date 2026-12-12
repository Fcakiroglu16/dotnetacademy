# .NET 11 JSON Lines Streaming with System.Text.Json

An event export can write one JSON value per line so consumers can process each event independently. .NET 11 adds a JSON Lines output mode for async streams.

Set `topLevelValues: true` on `SerializeAsyncEnumerable` to emit one compact value followed by LF, including the last value. The sample checks the exact output, then streams the events back with `DeserializeAsyncEnumerable`.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project src
```

Expected output

```text
{"Id":101}
{"Id":102}
```

The write and read both use topLevelValues. The MemoryStream keeps the example self-contained. For a file export you can give the serializer a FileStream and consume the file one record at a time.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/libraries#json-lines-output)
