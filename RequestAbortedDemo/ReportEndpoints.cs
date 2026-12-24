namespace RequestAbortedDemo;

public static class ReportEndpoints
{
    public static void MapReportEndpoints(this WebApplication app)
    {
        // 1. Ignores the token: keeps working after the client is gone.
        app.MapGet("/reports/ignore-token", async () =>
        {
            for (var step = 1; step <= 5; step++)
            {
                await Task.Delay(200);
                Log.Write("server", $"ignore-token step {step}/5");
            }

            Log.Write("server", "ignore-token built a report nobody will read");
            return TypedResults.Ok("report");
        });

        // 2. Flows the token: stops at the next await after the client hangs up.
        app.MapGet("/reports/flow-token", async (HttpContext http, CancellationToken ct) =>
        {
            Log.Write("server", $"bound token is RequestAborted: {ct == http.RequestAborted}");
            try
            {
                for (var step = 1; step <= 5; step++)
                {
                    await Task.Delay(200, ct);
                    Log.Write("server", $"flow-token step {step}/5");
                }

                return Results.Ok("report");
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                Log.Write("server", "flow-token stopped: the client hung up");
                return Results.Empty;
            }
        });

        // 3. Cancel the cheap part, never the commit.
        app.MapPost("/orders/{id:int}/confirm", async (int id, CancellationToken ct) =>
        {
            await Task.Delay(100, ct); // validation: safe to abandon
            Log.Write("server", $"order {id} validated, committing");

            await CommitAsync(id, CancellationToken.None); // once started, it must finish

            Log.Write("server", $"order {id} committed, client still there: {!ct.IsCancellationRequested}");
            return TypedResults.Ok(id);
        });
    }

    private static async Task CommitAsync(int orderId, CancellationToken ct)
    {
        await Task.Delay(400, ct); // stands in for SaveChangesAsync / a payment call
    }
}
