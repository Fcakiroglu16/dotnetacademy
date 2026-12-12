public interface IShippingWeight
{
    public static int ToBillableKilograms(int grams)
    {
        if (grams <= 0)
            throw new System.ArgumentOutOfRangeException(nameof(grams));

        return (int)System.Math.Ceiling(grams / 1000m);
    }
}
