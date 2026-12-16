# Add Blazor to an Existing ASP.NET Core MVC App One Component at a Time

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[Add Blazor to an Existing ASP.NET Core MVC App One Component at a Time](https://dotnetacademy.dev/lesson/add-blazor-to-an-existing-aspnet-core-mvc-app-one-component-at-a-time/492).

```cshtml
@* Views/Orders/Details.cshtml: an ordinary MVC view hosting one interactive component *@
<component type="typeof(OrderLinesEditor)" render-mode="ServerPrerendered" param-OrderId="Model.OrderId" />
```

```csharp
builder.Services.AddServerSideBlazor();
// ...
app.MapStaticAssets();
app.MapControllerRoute(name: "default", pattern: "{controller=Orders}/{action=Details}/{id=42}");
app.MapBlazorHub();
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- No database, Docker or JavaScript build: the order data lives in memory

## Projects

| Project | What it shows |
| --- | --- |
| `OrderDesk` | An MVC controller and view that embed a `ServerPrerendered` Razor component, a `Static` component, and prerendered state persisted with `PersistentComponentState` and `<persist-component-state />` |
| `OrderDesk.Tests` | 12 xUnit tests: 6 `WebApplicationFactory` tests for the prerendered page and 6 bUnit tests for the component's interactive behaviour and state |

## Run

```bash
dotnet run --project OrderDesk
```

Open http://localhost:5288/Orders/Details/42, change a quantity or remove a line. The console shows the order lines loaded once during prerendering and restored when the circuit starts.

```bash
dotnet test
```
