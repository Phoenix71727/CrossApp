namespace Infrastructure.Persistence;

public sealed class OrderRow
{
    public string Id { get; set; } = "";
    public string CustomerId { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public int Status { get; set; }
    public List<OrderLineRow> Lines { get; set; } = [];
}
