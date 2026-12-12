SampleApp.Build(args).Run();

public static class SampleApp
{
    public static WebApplication Build(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure?.Invoke(builder);
        builder.Services.AddOpenApi();
        var app = builder.Build();
        app.MapOpenApi();

        app.MapGet("/report", IResult (bool? plain) => plain == true
                ? Results.Text("ready")
                : Results.Ok(new Report("ready")))
            .Produces<Report>(StatusCodes.Status200OK, "application/json")
            .Produces<string>(StatusCodes.Status200OK, "text/plain");

        return app;
    }
}


public sealed record Report(string Status);
