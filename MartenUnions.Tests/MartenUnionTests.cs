using JasperFx;
using Marten;
using MartenUnions;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.PostgreSql;

namespace MartenUnions.Tests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder("postgres:17-alpine").WithLogger(NullLogger.Instance).Build();

    public DocumentStore Store { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        Store = MartenUnions.Store.Create(_postgres.GetConnectionString());
        await MartenUnions.Store.SeedInvoicesAsync(Store);
    }

    public async Task DisposeAsync()
    {
        await Store.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}

public sealed class MartenUnionTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private static string[] Names(IEnumerable<Invoice> invoices) => invoices.Select(i => i.Name).Order().ToArray();

    [Fact]
    public async Task Type_test_through_Value_finds_the_rows_holding_that_case()
    {
        await using var query = fixture.Store.QuerySession();

        Assert.Equal(["Alpha", "Beta"], Names(await InvoiceQueries.PaidByCard(query)));
    }

    [Fact]
    public async Task Member_of_a_case_matches_only_rows_holding_that_case_even_with_not_equals()
    {
        await using var query = fixture.Store.QuerySession();

        Assert.Equal(["Alpha"], Names(await InvoiceQueries.CardEndingWith(query, "1234")));
        // Gamma and Delta hold Cash, Epsilon holds nothing: none of them is "not 1234".
        Assert.Equal(["Beta"], Names(await InvoiceQueries.CardNotEndingWith(query, "1234")));
        Assert.Equal(["Gamma"], Names(await InvoiceQueries.CashOver(query, 50m)));
    }

    [Fact]
    public async Task Default_union_is_found_with_a_null_test_and_case_members_can_be_ordered_and_projected()
    {
        await using var query = fixture.Store.QuerySession();

        Assert.Equal(["Epsilon"], Names(await InvoiceQueries.Unpaid(query)));
        Assert.Equal(["Gamma", "Delta"], await InvoiceQueries.CashInvoicesByAmount(query));
    }

    [Fact]
    public async Task Union_is_stored_as_its_bare_case_and_read_back_as_the_same_case()
    {
        await using var query = fixture.Store.QuerySession();
        var gamma = (await InvoiceQueries.CashOver(query, 50m)).Single();

        Assert.Equal(new Cash(75m), gamma.Payment.Value);
        var json = await query.Json.FindByIdAsync<Invoice>(gamma.Id);
        Assert.Contains("\"Payment\": {\"Amount\": 75}", json);
    }

    [Fact]
    public async Task Appended_union_events_are_stored_as_their_case_and_one_Apply_handles_every_case()
    {
        var id = Guid.NewGuid();
        await using (var session = fixture.Store.LightweightSession())
        {
            session.Events.StartStream<Account>(id,
                new AccountOpened("Ada"),
                new AccountEvent(new AccountCredited(100m)),
                new AccountEvent(new AccountDebited(1m, "fee")),
                new AccountEvent(new AccountDebited(9m, "coffee")));
            await session.SaveChangesAsync();
        }

        await using var query = fixture.Store.QuerySession();
        var stored = await query.Events.FetchStreamAsync(id);
        Assert.Equal(
            ["account_opened", "account_credited", "account_debited", "account_debited"],
            stored.Select(e => e.EventTypeName));
        Assert.IsType<AccountDebited>(stored[2].Data);

        var account = await query.Events.AggregateStreamAsync<Account>(id);
        Assert.Equal(("Ada", 90m, 2), (account!.Owner, account.Balance, account.Debits));
    }

    [Fact]
    public async Task GroupBy_on_the_union_itself_is_refused_instead_of_guessed()
    {
        await using var query = fixture.Store.QuerySession();

        var ex = await Assert.ThrowsAsync<BadLinqExpressionException>(() => InvoiceQueries.CountPerPayment(query));
        Assert.Contains("GroupBy()", ex.Message);
    }

    [Fact]
    public async Task Appending_a_default_union_event_throws()
    {
        await using var session = fixture.Store.LightweightSession();

        Assert.Throws<InvalidOperationException>(() => session.Events.Append(Guid.NewGuid(), default(AccountEvent)));
    }
}
