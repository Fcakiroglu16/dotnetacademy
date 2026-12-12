# Normalize scientific instrument readings

An ingestion job reads concentrations reported in different units. A machine-readable decimal factor converts each measurement to mol/L. One input has an exponent far below the range of System.Decimal, so the job keeps the calculation in Decimal128.

The executable checks a routine nanomolar reading and a trace measurement separately. It parses the value and conversion factor with invariant culture before multiplying them.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world
```

```text
Routine reading: 2.5E-009 mol/L
Trace reading: 3E-041 mol/L
```
