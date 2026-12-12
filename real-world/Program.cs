using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Runtime.CompilerServices;

using var client = new HttpClient(new CarrierStub())
{
    BaseAddress = new Uri("https://quotes.example/")
};
var service = new ShippingQuotes(client);
Quote chosen = await service.ChooseAsync(CancellationToken.None);

if (chosen != new Quote("economy", 5.75m))
    throw new InvalidOperationException("The cheapest quote was not selected.");

MethodInfo method = typeof(ShippingQuotes).GetMethod(nameof(ShippingQuotes.ChooseAsync))!;
if (method.IsDefined(typeof(AsyncStateMachineAttribute)))
    throw new InvalidOperationException("The quote selector was built with a compiler state machine.");

Console.WriteLine(FormattableString.Invariant($"Selected carrier: {chosen.Carrier} at {chosen.Amount:0.00}"));
Console.WriteLine("Runtime Async compiled quote selector");

public sealed record Quote(string Carrier, decimal Amount);

public sealed class ShippingQuotes(HttpClient http)
{
    public async Task<Quote> ChooseAsync(CancellationToken cancellationToken)
    {
        Task<Quote> economy = GetAsync("economy", cancellationToken);
        Task<Quote> express = GetAsync("express", cancellationToken);
        Quote[] quotes = await Task.WhenAll(economy, express);
        return quotes.MinBy(quote => quote.Amount)!;
    }

    private async Task<Quote> GetAsync(string carrier, CancellationToken cancellationToken) =>
        await http.GetFromJsonAsync<Quote>($"rates/{carrier}", cancellationToken)
            ?? throw new InvalidOperationException("Carrier returned an empty quote.");
}

public sealed class CarrierStub : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();
        Quote quote = request.RequestUri?.AbsolutePath switch
        {
            "/rates/economy" => new("economy", 5.75m),
            "/rates/express" => new("express", 9.25m),
            _ => throw new InvalidOperationException("Unexpected carrier request.")
        };
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(quote) };
    }
}
