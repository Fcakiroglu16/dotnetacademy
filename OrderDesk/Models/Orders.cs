namespace OrderDesk.Models;

public sealed class OrderLineDto
{
    public int LineId { get; set; }
    public string Description { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public sealed record OrderDetailsViewModel(int OrderId, string OrderNumber, string Customer, string Notes);
