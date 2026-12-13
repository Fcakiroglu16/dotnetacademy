using JasperFx;
using Marten;
using MartenUnions;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.PostgreSql;

// A throwaway PostgreSQL in Docker; nothing to install or configure.
await using var postgres = new PostgreSqlBuilder("postgres:17-alpine").WithLogger(NullLogger.Instance).Build();
await postgres.StartAsync();

await using var store = Store.Create(postgres.GetConnectionString());
await Store.SeedInvoicesAsync(store);
await using var query = store.QuerySession();

Console.WriteLine("1) Querying a union member");
Console.WriteLine($"   paid by card:        {Names(await InvoiceQueries.PaidByCard(query))}");
Console.WriteLine($"   card ending 1234:    {Names(await InvoiceQueries.CardEndingWith(query, "1234"))}");
Console.WriteLine($"   card not ending 1234: {Names(await InvoiceQueries.CardNotEndingWith(query, "1234"))}");
Console.WriteLine($"   cash over 50:        {Names(await InvoiceQueries.CashOver(query, 50m))}");
Console.WriteLine($"   unpaid:              {Names(await InvoiceQueries.Unpaid(query))}");
Console.WriteLine($"   cash by amount desc: {string.Join(", ", await InvoiceQueries.CashInvoicesByAmount(query))}");

var gamma = (await InvoiceQueries.CashOver(query, 50m)).Single();
Console.WriteLine($"   Gamma loaded back:   {gamma.Payment.Value}");
Console.WriteLine($"   Gamma stored JSON:   {await query.Json.FindByIdAsync<Invoice>(gamma.Id)}");

Console.WriteLine("2) A union as an event");
var accountId = Guid.NewGuid();
await using (var session = store.LightweightSession())
{
    session.Events.StartStream<Account>(accountId,
        new AccountOpened("Ada"),
        new AccountEvent(new AccountCredited(100m)),
        new AccountEvent(new AccountDebited(1m, "fee")),
        new AccountEvent(new AccountDebited(9m, "coffee")));
    await session.SaveChangesAsync();
}

var stored = await query.Events.FetchStreamAsync(accountId);
Console.WriteLine($"   stored event types:  {string.Join(", ", stored.Select(e => e.EventTypeName))}");
var account = await query.Events.AggregateStreamAsync<Account>(accountId);
Console.WriteLine($"   aggregated:          owner={account!.Owner} balance={account.Balance} debits={account.Debits}");

Console.WriteLine("3) What Marten refuses");
try
{
    await InvoiceQueries.CountPerPayment(query);
}
catch (BadLinqExpressionException ex)
{
    Console.WriteLine($"   GroupBy(union):      {ex.GetType().Name}: {ex.Message}");
}

try
{
    await using var session = store.LightweightSession();
    session.Events.Append(accountId, default(AccountEvent));
    await session.SaveChangesAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"   append default union: {ex.GetType().Name}: {ex.Message}");
}

static string Names(IEnumerable<Invoice> invoices) => string.Join(", ", invoices.Select(i => i.Name).Order());
