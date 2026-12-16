using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using OrderDesk.Components;
using OrderDesk.Models;
using OrderDesk.Services;

namespace OrderDesk.Tests;

// The component on its own, rendered interactively by bUnit: no browser, no SignalR.
public class OrderLinesEditorTests : BunitContext
{
    private readonly InMemoryOrderService orders = new(NullLogger<InMemoryOrderService>.Instance);
    private readonly BunitPersistentComponentState state;

    public OrderLinesEditorTests()
    {
        Services.AddSingleton<IOrderService>(orders);
        state = AddBunitPersistentComponentState();
        SetRendererInfo(new RendererInfo("Server", isInteractive: true)); // the component logs its renderer
    }

    private IRenderedComponent<OrderLinesEditor> RenderOrder42() =>
        Render<OrderLinesEditor>(p => p.Add(c => c.OrderId, 42));

    [Fact]
    public void Without_saved_state_it_loads_the_lines_from_the_service()
    {
        var cut = RenderOrder42();

        Assert.Equal(1, orders.LineLoads);
        Assert.Equal(3, cut.FindAll("tr[data-line]").Count);
        Assert.Equal("202.40", cut.Find(".total").TextContent);
    }

    [Fact]
    public void While_prerendering_it_saves_the_lines_into_the_page_state()
    {
        RenderOrder42();

        state.TriggerOnPersisting();

        Assert.True(state.TryTake<List<OrderLineDto>>("order-lines-42", out var saved));
        Assert.Equal(["Mechanical keyboard", "USB-C cable", "Monitor arm"], saved!.Select(l => l.Description));
    }

    [Fact]
    public void With_saved_state_it_does_not_query_the_service_again()
    {
        state.Persist("order-lines-42", new List<OrderLineDto>
        {
            new() { LineId = 9, Description = "From the prerendered page", Quantity = 2, UnitPrice = 10m },
        });

        var cut = RenderOrder42();

        Assert.Equal(0, orders.LineLoads);
        Assert.Contains("From the prerendered page", cut.Markup);
        Assert.Equal("20.00", cut.Find(".total").TextContent);
    }

    [Fact]
    public void Invalid_quantity_shows_an_error_and_changes_nothing()
    {
        var cut = RenderOrder42();

        cut.Find("tr[data-line='2'] input").Change("0");

        Assert.Equal("Quantity must be a whole number of 1 or more.", cut.Find(".error").TextContent);
        Assert.Equal("202.40", cut.Find(".total").TextContent);
    }

    [Fact]
    public async Task Changing_a_quantity_updates_the_service_and_the_total()
    {
        var cut = RenderOrder42();

        cut.Find("tr[data-line='2'] input").Change("5");

        Assert.Equal("217.40", cut.Find(".total").TextContent);       // 89.90 + 5 x 7.50 + 90.00
        var stored = await orders.GetLinesAsync(42);
        Assert.Equal(5, stored.Single(l => l.LineId == 2).Quantity);
    }

    [Fact]
    public async Task Removing_a_line_updates_the_service_and_the_table()
    {
        var cut = RenderOrder42();

        cut.Find("tr[data-line='1'] button").Click();

        Assert.Equal(2, cut.FindAll("tr[data-line]").Count);
        Assert.Equal("112.50", cut.Find(".total").TextContent);       // 22.50 + 90.00
        Assert.DoesNotContain(await orders.GetLinesAsync(42), l => l.LineId == 1);
    }
}
