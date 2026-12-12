# Route return requests to the right queue

A customer service system evaluates return requests before dispatching them to a queue. Approved returns carry a label number, requests above the automatic refund limit carry an amount for manual review, and expired requests carry a denial reason.

The closed decision type keeps those payloads with their respective cases. The verification feeds one request through each branch and checks the full dispatch message. A new decision would need a corresponding dispatch policy.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world
```

```text
LABEL R-17
REVIEW 250.00
DENY return window expired
```
