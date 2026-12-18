using Meziantou.Framework.WasmEngine;

// One runtime for the app: it compiles modules and is thread-safe.
// MaxMemorySize caps every plugin's linear memory at 1 MiB.
using var runtime = new WasmRuntime(new WasmRuntimeOptions { MaxMemorySize = 1024 * 1024 });

var discount = runtime.Compile(WasmRuntime.WatToWasm(Plugins.Discount));
foreach (var import in discount.Imports)
    Console.WriteLine($"Plugin needs: {import.Module}.{import.Name} ({import.Type.Kind})");

foreach (var quantity in new[] { 3, 8 })
    Console.WriteLine($"Cart of {quantity}: {Run(discount, quantity)}");

Console.WriteLine($"Infinite loop: {Run(runtime.Compile(WasmRuntime.WatToWasm(Plugins.InfiniteLoop)), 1)}");
Console.WriteLine($"Memory hog:    {Run(runtime.Compile(WasmRuntime.WatToWasm(Plugins.MemoryHog)), 1)}");
Console.WriteLine($"Recursion:     {Run(runtime.Compile(WasmRuntime.WatToWasm(Plugins.Recursion)), 1)}");
Console.WriteLine("Host is still running.");

string Run(WasmModule plugin, int quantity)
{
    // A store holds one plugin's state. CheckInterrupt is polled while wasm code runs.
    using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
    using var store = runtime.CreateStore(new WasmStoreOptions
    {
        CheckInterrupt = timeout.Token.ThrowIfCancellationRequested,
    });

    // The only door to the host: a function that returns the cart quantity.
    var cartQuantity = store.CreateFunction(
        new WasmFunctionType([], [WasmValueType.I32]),
        (args, results) => results[0] = WasmValue.FromI32(quantity));
    var imports = new WasmImports().Define("host", "cart_quantity", cartQuantity);

    try
    {
        var instance = store.Instantiate(plugin, imports);
        var result = instance.GetFunction("discount_percent")!.Call();
        return $"returned {result[0].I32}";
    }
    catch (OperationCanceledException)
    {
        return "stopped after 200 ms";
    }
    catch (WasmTrapException ex)
    {
        return $"trapped: {ex.TrapKind}";
    }
}
