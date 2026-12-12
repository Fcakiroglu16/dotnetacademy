# C# 15 Memory Safety Preview and Unsafe Call Sites

The memory safety preview makes the code that reads through a pointer easier to identify. The preview syntax lets this example take an address in ordinary code and put the read inside an explicit unsafe expression.

`LangVersion=preview` enables the syntax, `AllowUnsafeBlocks` permits explicit unsafe contexts, and `updated-memory-safety-rules` makes an `unsafe` member require an unsafe call site. The sample reads a live local variable during its lifetime.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project src
```

Expected output

```text
Temperature: 21
```

The unsafe modifier on Read marks the call boundary. The unsafe expression at the caller acknowledges the boundary, and the one around `*address` marks the actual dereference.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15#memory-safety)
