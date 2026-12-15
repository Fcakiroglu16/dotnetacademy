namespace ShopQueries;

public record OrderItemDto(int Id, string ProductName, int Quantity, decimal UnitPrice);
public record OrderNoteDto(int Id, string Body, DateTime CreatedAt);
public record OrderDetailDto(int Id, string OrderNumber, string Status, DateTime OrderDate, decimal Total,
    List<OrderItemDto> Items, List<OrderNoteDto> Notes);

public record OrderDto(int Id, int CustomerId, string OrderNumber, string Status, DateTime OrderDate, decimal Total);

public record OrderSummaryDto(int Id, string OrderNumber, DateTime OrderDate, int ItemCount, decimal ItemTotal);
