using Microsoft.AspNetCore.Routing;

SampleApp.Build(args).Run();

public static class SampleApp
{
    public static WebApplication Build(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure?.Invoke(builder);
        builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
        var app = builder.Build();

        app.MapGet("/orders", (int limit) => Results.Ok(new { limit }))
            .AddEndpointFilter(async (context, next) =>
            {
                object? result = await next(context);
                return context.HttpContext.Response.StatusCode == StatusCodes.Status400BadRequest
                    ? Results.BadRequest(new { error = "A numeric limit is required." })
                    : result;
            });

        return app;
    }
}

