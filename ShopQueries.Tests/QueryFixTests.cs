using ShopQueries;

namespace ShopQueries.Tests;

// One seeded database for the whole class: the tests only read from it.
public class QueryFixTests(ShopFixture fixture) : IClassFixture<ShopFixture>
{
    private static readonly DateTime From = new(2026, 6, 1);
    private readonly ShopDatabase _shop = fixture.Shop;

    private async Task<(T Result, int Commands, int Rows, List<string> Sql)> Measure<T>(Func<ShopContext, Task<T>> query)
    {
        await using var db = _shop.CreateContext();
        _shop.Counter.Reset();
        var result = await query(db);
        return (result, _shop.Counter.CommandCount, _shop.Counter.RowsRead, _shop.Counter.Sql.ToList());
    }

    [Fact]
    public async Task Two_collection_includes_return_items_times_notes_rows()
    {
        var slow = await Measure(db => new SlowOrderQueries(db).GetOrderDetailAsync(1));

        Assert.Equal(1, slow.Commands);
        Assert.Equal(ShopDatabase.BigOrderItems * ShopDatabase.BigOrderNotes, slow.Rows);
    }

    [Fact]
    public async Task Split_projection_reads_one_row_per_child_and_returns_the_same_detail()
    {
        var slow = await Measure(db => new SlowOrderQueries(db).GetOrderDetailAsync(1));
        var fast = await Measure(db => new FastOrderQueries(db).GetOrderDetailAsync(1));

        Assert.Equal(3, fast.Commands);
        Assert.Equal(1 + ShopDatabase.BigOrderItems + ShopDatabase.BigOrderNotes, fast.Rows);
        Assert.Equal(slow.Result!.Items, fast.Result!.Items);
        Assert.Equal(slow.Result.Notes, fast.Result.Notes);
        Assert.Equal(slow.Result.OrderNumber, fast.Result.OrderNumber);
    }

    [Fact]
    public async Task Filtering_in_memory_reads_every_order_and_sends_no_where_clause()
    {
        var slow = await Measure(db => new SlowOrderQueries(db).SearchAsync("Paid", From));

        Assert.Equal(ShopDatabase.OrderCount, slow.Rows);
        Assert.DoesNotContain("WHERE", slow.Sql.Single());
    }

    [Fact]
    public async Task Filtering_in_sql_reads_only_the_matches_in_the_same_order()
    {
        var slow = await Measure(db => new SlowOrderQueries(db).SearchAsync("Paid", From));
        var fast = await Measure(db => new FastOrderQueries(db).SearchAsync("Paid", From));

        var sql = fast.Sql.Single();
        Assert.Contains("WHERE", sql);
        Assert.Contains("ORDER BY", sql);
        Assert.Equal(fast.Result.Count, fast.Rows);
        Assert.Equal(slow.Result, fast.Result);
    }

    [Fact]
    public async Task Loop_runs_one_extra_query_per_order()
    {
        var slow = await Measure(db => new SlowOrderQueries(db).GetOrderSummariesAsync(1));

        Assert.Equal(ShopDatabase.CustomerOneOrders, slow.Result.Count);
        Assert.Equal(1 + ShopDatabase.CustomerOneOrders, slow.Commands);
    }

    [Fact]
    public async Task Projection_with_count_and_sum_needs_one_query_and_gives_the_same_totals()
    {
        var slow = await Measure(db => new SlowOrderQueries(db).GetOrderSummariesAsync(1));
        var fast = await Measure(db => new FastOrderQueries(db).GetOrderSummariesAsync(1));

        Assert.Equal(1, fast.Commands);
        Assert.Equal(ShopDatabase.CustomerOneOrders, fast.Rows);
        Assert.Contains("COUNT(*)", fast.Sql.Single());
        Assert.Equal(slow.Result, fast.Result);
    }
}

public sealed class ShopFixture : IDisposable
{
    public ShopDatabase Shop { get; } = new();
    public void Dispose() => Shop.Dispose();
}
