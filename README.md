# .NET 11 Runtime Async and Compiler-Generated State Machines

Runtime Async lets .NET manage suspension and resumption of eligible async methods. One practical way to see what changed is to compile the same method twice and inspect its state-machine metadata.

`Features=runtime-async=on` opts a `net11.0` project into Runtime Async. The sample compares the emitted `AsyncStateMachineAttribute` with the option enabled and disabled. This demonstrates a compilation difference. Measuring latency or allocations requires a benchmark suited to your workload.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project src
```

Expected output

```text
Count: 3
Compiler-generated state machine: False
```

Run the second command with runtime async disabled and the same method reports True for the compiler-generated state machine. The sample checks metadata and the result returned after Task.Yield.

```bash
dotnet run --project src --artifacts-path artifacts/classic -p:Features=runtime-async=off
```

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/runtime#runtime-async)
