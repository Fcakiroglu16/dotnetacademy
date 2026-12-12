# Reconcile settlements with split payments

A daily ledger compares issued invoices with settled payments. A single invoice can be paid in installments, so the job aggregates the payment feed first. A full join can then report exact matches, missing settlements, partial settlements, and unmatched payments in one pass.

The verification includes two payments that settle one invoice exactly, a missing payment, a partial settlement, and a payment with no invoice. This keeps the report at one row per invoice identifier.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world
```

```text
INV-101 settled
INV-102 missing payment
INV-103 short by 10.00
INV-999 unmatched payment
```
