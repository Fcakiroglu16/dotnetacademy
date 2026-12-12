# Expose a stock export as JSON and CSV

An inventory API serves typed JSON to an internal application and CSV to warehouse reporting software. The same endpoint returns status 200 for both representations. Its OpenAPI description declares both formats for client tooling.

The verification sends both requests against the app and checks the returned content type and body. It then reads the generated OpenAPI document and checks that both media types appear under the 200 response.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world
```

```text
200 application/json: 2 stock rows
200 text/csv: 2 stock rows
OpenAPI declares JSON and CSV.
```

Use `dotnet run --project real-world -- --serve` to start the example as a local HTTP app.
