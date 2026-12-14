namespace Variant.CiBuild;

public static class Thrower
{
    public static void Fail() =>
        throw new InvalidOperationException("Thrown from Variant.CiBuild");
}
