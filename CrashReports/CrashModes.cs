using System.Runtime.InteropServices;

namespace CrashReports;

public static class CrashModes
{
    public static readonly string[] All =
        ["unhandled", "failfast", "overflow", "access-violation", "exit", "killed"];

    public static void Run(string mode)
    {
        switch (mode)
        {
            case "unhandled": Checkout.Submit(itemCount: 0); break;
            case "failfast": Environment.FailFast("Payment state is corrupt."); break;
            case "overflow": Recurse(0); break;
            case "access-violation": Marshal.ReadInt32(IntPtr.Zero); break;
            case "exit": Environment.Exit(3); break;
            case "killed": Thread.Sleep(Timeout.Infinite); break;
        }
    }

    static int Recurse(int depth) => Recurse(depth + 1) + 1;
}

public static class Checkout
{
    public static void Submit(int itemCount) => Validate(itemCount);

    static void Validate(int itemCount)
    {
        if (itemCount == 0)
            throw new InvalidOperationException("The cart is empty.");
    }
}
