# ASP.NET Core 11 OpenAPI Documents Multiple Response Media Types

An endpoint can return JSON for applications and plain text for a command-line client. ASP.NET Core 11 preserves both declared response types for the same HTTP status in the generated OpenAPI document.

Call `Produces` once for each media type. These calls describe the endpoint. The handler still chooses the actual response. The verification project checks both HTTP results and confirms that OpenAPI contains the two media types under status 200.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project tests
```

Expected output

```text
200 application/json
200 text/plain
OpenAPI 200 declares both media types.
```

The verification project checks both response bodies and the generated OpenAPI document through TestServer. The handler chooses the response from a query parameter so both cases are easy to reproduce.

Run `dotnet run --project src` to start the app with Kestrel.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-11#openapi-schemas-better-match-aspnet-core-behavior)
