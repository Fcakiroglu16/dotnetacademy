// Plugins arrive as WebAssembly. Here they are written in the WebAssembly text format (WAT)
// so the sample needs no compiler; a real plugin would be a .wasm file built from Rust, C or Go.
static class Plugins
{
    // A well-behaved plugin: discount = 10% per item above 5, using a host function for the quantity.
    public const string Discount = """
        (module
          (import "host" "cart_quantity" (func $cart_quantity (result i32)))
          (func (export "discount_percent") (result i32)
            (local $q i32)
            (local.set $q (call $cart_quantity))
            (if (result i32) (i32.gt_s (local.get $q) (i32.const 5))
              (then (i32.mul (i32.sub (local.get $q) (i32.const 5)) (i32.const 10)))
              (else (i32.const 0)))))
        """;

    // Never returns.
    public const string InfiniteLoop = """
        (module (func (export "discount_percent") (result i32) (loop $l (br $l)) (i32.const 0)))
        """;

    // Tries to grow its memory by 1000 pages of 64 KiB (about 62 MiB).
    public const string MemoryHog = """
        (module (memory 1)
          (func (export "discount_percent") (result i32) (memory.grow (i32.const 1000))))
        """;

    // Calls itself forever.
    public const string Recursion = """
        (module (func $f (export "discount_percent") (result i32) (call $f)))
        """;
}
