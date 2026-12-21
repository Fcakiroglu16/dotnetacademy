namespace WebhookSignatures;

public sealed record OrderPaid(string OrderId, decimal Amount);

public sealed class Fulfilment
{
    private int _shipped;
    public int Shipped => _shipped;
    public void Ship(OrderPaid order) => Interlocked.Increment(ref _shipped);
}

public static class WebhookApp
{
    public static WebApplication Build(string secret)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<Fulfilment>();
        builder.Services.AddOptions<WebhookOptions>()
            .Configure(o => o.Secret = secret)
            .Validate(o => o.Secret.StartsWith("whsec_"), "A webhook secret is required.")
            .ValidateOnStart();

        var app = builder.Build();

        app.MapPost("/webhooks/payments", (WebhookMessage message, Fulfilment fulfilment) =>
            {
                var order = message.ReadJson<OrderPaid>()!;
                fulfilment.Ship(order);
                return Results.Ok();
            })
            .AddEndpointFilter<VerifyWebhookFilter>();

        return app;
    }

    public static Uri BaseAddress(this WebApplication app) => new(app.Urls.First());
}
