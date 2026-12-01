using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfOrderStore(AppDbContext db) : IOrderStore
{
    private static Order ToDomain(OrderRow row)
    {
        var order = Order.Create(row.Id, row.CustomerId, row.CreatedAt);

        foreach (var line in row.Lines)
        {
            order.AddLine(line.ProductId, line.ProductName, line.Price, line.Quantity);
        }

        var status = (OrderStatus)row.Status;
        if (status == OrderStatus.Confirmed && order.Lines.Count > 0)
        {
            order.Confirm();
        }
        else if (status == OrderStatus.Cancelled)
        {
            order.Cancel();
        }

        return order;
    }

    private static OrderRow ToRow(Order order) => new()
    {
        Id = order.Id,
        CustomerId = order.CustomerId,
        CreatedAt = order.CreatedAt,
        Status = (int)order.Status,
        Lines = order.Lines.Select(l => new OrderLineRow
        {
            OrderId = order.Id,
            ProductId = l.ProductId,
            ProductName = l.ProductName,
            Price = l.Price,
            Quantity = l.Quantity
        }).ToList()
    };

    public IReadOnlyList<Order> List() =>
        db.Orders
            .Include(o => o.Lines)
            .AsNoTracking()
            .OrderBy(o => o.CreatedAt)
            .AsEnumerable()
            .Select(ToDomain)
            .ToList();

    public Order? GetById(string id) =>
        db.Orders
            .Include(o => o.Lines)
            .AsNoTracking()
            .SingleOrDefault(o => o.Id == id) is { } row
            ? ToDomain(row)
            : null;

    public IReadOnlyList<Order> Find(Func<Order, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return db.Orders
            .Include(o => o.Lines)
            .AsNoTracking()
            .AsEnumerable()
            .Select(ToDomain)
            .Where(predicate)
            .ToList();
    }

    public void Add(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);
        db.Orders.Add(ToRow(item));
        db.SaveChanges();
    }

    public void Update(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var row = db.Orders.Include(o => o.Lines).Single(o => o.Id == item.Id);

        row.CustomerId = item.CustomerId;
        row.CreatedAt = item.CreatedAt;
        row.Status = (int)item.Status;

        db.OrderLines.RemoveRange(row.Lines);
        row.Lines = item.Lines.Select(l => new OrderLineRow
        {
            OrderId = item.Id,
            ProductId = l.ProductId,
            ProductName = l.ProductName,
            Price = l.Price,
            Quantity = l.Quantity
        }).ToList();

        db.SaveChanges();
    }

    public bool Remove(string id)
    {
        var row = db.Orders.SingleOrDefault(o => o.Id == id);
        if (row is null) return false;

        db.Orders.Remove(row);
        db.SaveChanges();
        return true;
    }
}
