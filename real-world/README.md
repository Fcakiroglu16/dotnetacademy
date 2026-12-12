# Share a shipping weight rule across callers

A carrier bills parcels in whole kilograms with a minimum of one kilogram. The shared contracts assembly exposes that conversion as a static helper on the interface, so checkout and fulfillment callers can apply the same rule.

The contract builds with C# 15 for .NET Standard 1.6 and the caller runs on .NET 11. The executable verifies a parcel below the minimum, an exact kilogram, and a parcel that rounds up.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world/App
```

```text
450 g → 1 kg
1000 g → 1 kg
1001 g → 2 kg
```
