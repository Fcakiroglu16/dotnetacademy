public static class OrderFixture
{
    public static OrderLine[] Lines =>
    [
        new("ORD-42", "CH-02", "B-01", 1, false),
        new("ORD-43", "CH-04", "A-02", 1, false),
        new("ORD-42", "CH-01", "A-03", 2, false),
        new("ORD-42", "CH-03", "C-05", 4, true)
    ];
}
