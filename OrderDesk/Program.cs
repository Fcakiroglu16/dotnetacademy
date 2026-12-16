using OrderDesk.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddServerSideBlazor();                       // new: Blazor Server services
builder.Services.AddSingleton<IOrderService, InMemoryOrderService>();

var app = builder.Build();

app.MapStaticAssets();                                        // serves _framework/blazor.server.js

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Orders}/{action=Details}/{id=42}");

app.MapBlazorHub();                                           // new: the SignalR hub for circuits

app.Run();

public partial class Program;
