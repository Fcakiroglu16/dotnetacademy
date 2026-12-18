# Run Sandboxed WebAssembly Plugins in .NET with WasmEngine

![cover](cover.png)

Sample for the lesson [Run Sandboxed WebAssembly Plugins in .NET with WasmEngine](https://dotnetacademy.dev/lesson/run-sandboxed-webassembly-plugins-in-net-with-wasmengine/498) on dotnetacademy.dev.

A console host runs WebAssembly plugins with Meziantou.Framework.WasmEngine, an engine written in C#. One plugin computes a discount through a host function; three hostile plugins (an infinite loop, a memory hog and endless recursion) are stopped by a timeout, a memory cap and trap handling.

```csharp
using var store = runtime.CreateStore(new WasmStoreOptions
{
    CheckInterrupt = timeout.Token.ThrowIfCancellationRequested,
});

var cartQuantity = store.CreateFunction(
    new WasmFunctionType([], [WasmValueType.I32]),
    (args, results) => results[0] = WasmValue.FromI32(quantity));
var imports = new WasmImports().Define("host", "cart_quantity", cartQuantity);
```

## Requirements

- .NET 11 SDK (built and run with 11.0.100)
- `Meziantou.Framework.WasmEngine` 1.0.5
- No WebAssembly toolchain: plugins are written in WAT and converted in code

## Projects

| Project | What it shows |
| --- | --- |
| `WasmPlugins` | Compiling WAT plugins, listing imports, a host function, a 200 ms deadline, a 1 MiB memory cap and `WasmTrapException` handling |

## Run

```bash
dotnet run --project WasmPlugins
```
