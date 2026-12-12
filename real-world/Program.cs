ReturnRequest[] requests = [new(17, 8, 45m), new(18, 10, 250m), new(19, 35, 19m)];
string[] messages = requests.Select(Evaluate).Select(Dispatch).ToArray();

if (!messages.SequenceEqual(["LABEL R-17", "REVIEW 250.00", "DENY return window expired"]))
    throw new InvalidOperationException("A return was dispatched to the wrong queue.");

foreach (string message in messages)
    Console.WriteLine(message);

static ReturnDecision Evaluate(ReturnRequest request)
{
    if (request.DaysSinceDelivery > 30)
        return new Denied("return window expired");
    if (request.Amount >= 200m)
        return new ManualReview(request.Amount);
    return new Approved($"R-{request.OrderId}");
}

static string Dispatch(ReturnDecision decision) => decision switch
{
    Approved(var label) => $"LABEL {label}",
    ManualReview(var amount) => FormattableString.Invariant($"REVIEW {amount:0.00}"),
    Denied(var reason) => $"DENY {reason}"
};

public sealed record ReturnRequest(int OrderId, int DaysSinceDelivery, decimal Amount);
public closed record ReturnDecision;
public sealed record Approved(string Label) : ReturnDecision;
public sealed record ManualReview(decimal Amount) : ReturnDecision;
public sealed record Denied(string Reason) : ReturnDecision;
