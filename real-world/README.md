# Return consistent errors from a shipment listing

An operations dashboard calls a paged shipments endpoint. A malformed page size should return an error the UI can render. A value that binds correctly but falls outside the accepted business range should retain its separate validation response.

The TestServer run checks a valid request, a malformed value, and a value outside the supported range. It checks the problem response content type and the error codes clients use to handle the two failure paths.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world
```

```text
200 shipment page
400 invalid_query_parameter
422 unsupported_page_size
```

Use `dotnet run --project real-world -- --serve` to start the example as a local HTTP app.
