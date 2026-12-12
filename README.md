# ASP.NET Core 11 Endpoint Filters Observe Binding Failures

A Minimal API endpoint can receive a query value that fails binding before the handler runs. ASP.NET Core 11 lets the endpoint filter pipeline observe that failure and return a consistent error payload.

The filter invokes `next` and examines the response status. `ThrowOnBadRequest = false` keeps the sample behavior consistent across hosting environments. The branch includes a verification project for one valid request and one invalid value.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project tests
```

Expected output

```text
200 {"limit":3}
400 {"error":"A numeric limit is required."}
```

The valid request reaches the handler and the invalid one receives the filter’s error body. The verification project starts the same app with TestServer, so it exercises routing, binding and serialization in memory.

Run `dotnet run --project src` to start the app with Kestrel.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-11#endpoint-filters-observe-parameter-binding-failures)
