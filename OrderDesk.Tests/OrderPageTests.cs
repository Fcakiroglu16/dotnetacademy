using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using OrderDesk.Services;

namespace OrderDesk.Tests;

// The whole MVC app in memory: controller, view, layout and the embedded component.
public class OrderPageTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Mvc_view_contains_the_prerendered_component_html()
    {
        string html = await factory.CreateClient().GetStringAsync("/Orders/Details/42");

        Assert.Contains("<h1>Order SO-00042</h1>", html);                 // from the MVC view
        Assert.Contains("<td>Mechanical keyboard</td>", html);            // from the component
        Assert.Contains("<th class=\"total\">202.40</th>", html);         // 89.90 + 3 x 7.50 + 2 x 45.00
        Assert.Contains("Deliver to the back entrance.", html);           // MVC markup after the component
    }

    [Fact]
    public async Task Page_marks_the_component_for_a_circuit_and_carries_its_state()
    {
        string html = await factory.CreateClient().GetStringAsync("/Orders/Details/42");

        // ServerPrerendered leaves a marker that blazor.server.js turns into a live component.
        Assert.Contains("<!--Blazor:{\"type\":\"server\"", html);
        // <persist-component-state /> writes the protected state blob before </body>.
        Assert.Contains("<!--Blazor-Server-Component-State:", html);
        Assert.Contains("<script src=\"_framework/blazor.server.js\"></script>", html);
    }

    [Fact]
    public async Task Static_render_mode_produces_plain_html()
    {
        string html = await factory.CreateClient().GetStringAsync("/Orders/Details/42");

        Assert.Contains("<span class=\"badge badge-open\">Open</span>", html);
        int badge = html.IndexOf("badge-open", StringComparison.Ordinal);
        int lastMarkerBeforeBadge = html.LastIndexOf("<!--Blazor:", badge, StringComparison.Ordinal);
        // The only marker before the badge belongs to HeadOutlet in <head>, not to the badge.
        Assert.True(lastMarkerBeforeBadge < html.IndexOf("</head>", StringComparison.Ordinal));
    }

    [Fact]
    public async Task One_page_request_loads_the_order_lines_once()
    {
        var orders = (InMemoryOrderService)factory.Services.GetRequiredService<IOrderService>();
        int before = orders.LineLoads;

        await factory.CreateClient().GetStringAsync("/Orders/Details/42");

        Assert.Equal(before + 1, orders.LineLoads);
    }

    [Fact]
    public async Task Framework_serves_the_blazor_server_script()
    {
        var response = await factory.CreateClient().GetAsync("/_framework/blazor.server.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await response.Content.ReadAsByteArrayAsync()).Length > 10_000);
    }

    [Fact]
    public async Task Unknown_order_is_still_a_normal_mvc_404()
    {
        var response = await factory.CreateClient().GetAsync("/Orders/Details/7");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
