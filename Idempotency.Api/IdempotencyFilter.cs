using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Idempotency.Api;

/// <summary>
/// Makes a POST endpoint idempotent per user and Idempotency-Key:
/// the first request with a key runs the handler and stores its response,
/// a repeat with the same key and the same body gets that response again,
/// a repeat while the first is still running gets 409, and a repeat with a different body gets 422.
/// </summary>
public sealed class IdempotencyFilter<TRequest>(OrdersDb db, TimeProvider clock, IOptions<JsonOptions> json) : IEndpointFilter
    where TRequest : class
{
    public const string KeyHeader = "Idempotency-Key";
    public const string ReplayedHeader = "Idempotent-Replayed";
    public const string UserHeader = "X-User-Id"; // demo only: a real API takes the user from the authenticated principal

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var key = http.Request.Headers[KeyHeader].ToString();
        var userId = http.Request.Headers[UserHeader].ToString();

        if (string.IsNullOrWhiteSpace(key) || key.Length > 100)
        {
            return TypedResults.Problem(statusCode: 400, title: "Missing Idempotency-Key",
                detail: $"Send a unique {KeyHeader} header (at most 100 characters) with every POST.");
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            return TypedResults.Problem(statusCode: 400, title: $"Missing {UserHeader}");
        }

        var request = context.Arguments.OfType<TRequest>().Single();
        var requestHash = Convert.ToHexString(
            SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request, json.Value.SerializerOptions)));

        // 1. Claim the key. The unique index on (UserId, Key) lets exactly one request win, even under concurrency.
        var record = new IdempotencyRecord
        {
            UserId = userId,
            Key = key,
            RequestHash = requestHash,
            Status = IdempotencyStatus.InProgress,
            CreatedAt = clock.GetUtcNow().UtcDateTime,
        };
        db.IdempotencyRecords.Add(record);

        try
        {
            await db.SaveChangesAsync(http.RequestAborted);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            // 2. Someone already owns this key: decide from the stored record, never run the handler again.
            db.ChangeTracker.Clear();
            var existing = await db.IdempotencyRecords.AsNoTracking()
                .SingleAsync(r => r.UserId == userId && r.Key == key, http.RequestAborted);

            if (existing.RequestHash != requestHash)
            {
                return TypedResults.Problem(statusCode: 422, title: "Idempotency-Key reused",
                    detail: "This key was already used for a different request body.");
            }

            if (existing.Status == IdempotencyStatus.InProgress)
            {
                return TypedResults.Problem(statusCode: 409, title: "Request in progress",
                    detail: "A request with this key is still being processed. Retry later.");
            }

            http.Response.Headers[ReplayedHeader] = "true";
            return Results.Text(existing.ResponseBody, "application/json", Encoding.UTF8, existing.ResponseStatusCode);
        }

        // 3. We own the key: run the handler.
        object? result;
        try
        {
            result = await next(context);
        }
        catch
        {
            await ReleaseAsync(record.Id); // a crash must not lock the key forever: let the client retry
            throw;
        }

        var inner = result is INestedHttpResult nested ? nested.Result : result as IResult;
        var statusCode = (inner as IStatusCodeHttpResult)?.StatusCode ?? StatusCodes.Status200OK;
        if (statusCode >= 500)
        {
            await ReleaseAsync(record.Id);
            return result;
        }

        // 4. Store the response so a retry gets exactly the same answer.
        var value = (inner as IValueHttpResult)?.Value;
        var body = value is null ? null : JsonSerializer.Serialize(value, value.GetType(), json.Value.SerializerOptions);
        var completedAt = clock.GetUtcNow().UtcDateTime;
        await db.IdempotencyRecords.Where(r => r.Id == record.Id).ExecuteUpdateAsync(s => s
            .SetProperty(r => r.Status, IdempotencyStatus.Completed)
            .SetProperty(r => r.ResponseStatusCode, statusCode)
            .SetProperty(r => r.ResponseBody, body)
            .SetProperty(r => r.CompletedAt, completedAt));

        return result;
    }

    private Task ReleaseAsync(long recordId) =>
        db.IdempotencyRecords.Where(r => r.Id == recordId).ExecuteDeleteAsync();
}
