# ASP.NET Core 11 Async Validation: Database Checks Before Your Minimal API Runs

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[ASP.NET Core 11 Async Validation: Database Checks Before Your Minimal API Runs](https://dotnetacademy.dev/lesson/aspnet-core-11-async-validation-database-checks-before-your-minimal-api-runs/503).

```csharp
public sealed class NotBookedYetAttribute : AsyncValidationAttribute
{
    protected override async Task<ValidationResult?> IsValidAsync(
        object? value, ValidationContext context, CancellationToken cancellationToken)
    // ... looks the email up, returns an error keyed on Email
}

public sealed class BookSeat : IAsyncValidatableObject
{
    // ... ValidateAsync checks workshop exists, is open and has enough free seats
}

builder.Services.AddValidation(); // rules run before the handler; failures return 400
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- Nothing else: no packages, no database. `WorkshopStore` is an in-memory stand-in with async methods

## Projects

| Project | What it shows |
| --- | --- |
| `AsyncValidation` | A minimal API with an `AsyncValidationAttribute` property rule, an `IAsyncValidatableObject` cross-field rule, and a console run that posts five requests and prints status codes, errors and the number of store lookups per request |

## Run

```bash
dotnet run --project AsyncValidation
```
