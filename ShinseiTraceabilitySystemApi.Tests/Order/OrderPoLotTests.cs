using Microsoft.EntityFrameworkCore;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Tests.Orders;

public class OrderPoLotTests
{
    [Fact]
    public async Task References_SupportMultipleLotsPerPoAndMultiplePosPerLot()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new AppDbContext(options);
        var firstPo = new OrderPO { PONumber = "PO-1" };
        var secondPo = new OrderPO { PONumber = "PO-2" };
        var firstLot = new OrderLot { LotNumber = "LOT-1" };
        var secondLot = new OrderLot { LotNumber = "LOT-2" };
        var reference = new OrderPoLot { OrderPO = firstPo, OrderLot = firstLot };

        context.OrderPoLots.AddRange(
            reference,
            new OrderPoLot { OrderPO = firstPo, OrderLot = secondLot },
            new OrderPoLot { OrderPO = secondPo, OrderLot = firstLot });
        context.Orders.Add(new Order
        {
            OrderNumber = "ORD-1",
            OrderType = "PART",
            PCBModelFace = 'A',
            OrderPoLot = reference
        });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var po = await context.OrderPOs.Include(x => x.OrderPoLots)
            .SingleAsync(x => x.PONumber == "PO-1");
        var lot = await context.OrderLots.Include(x => x.OrderPoLots)
            .SingleAsync(x => x.LotNumber == "LOT-1");
        var order = await context.Orders
            .Include(x => x.OrderPoLot.OrderPO)
            .Include(x => x.OrderPoLot.OrderLot)
            .SingleAsync();

        Assert.Equal(2, po.OrderPoLots.Count);
        Assert.Equal(2, lot.OrderPoLots.Count);
        Assert.Equal("PO-1", order.OrderPoLot.OrderPO.PONumber);
        Assert.Equal("LOT-1", order.OrderPoLot.OrderLot.LotNumber);
        Assert.Contains(context.Model.FindEntityType(typeof(OrderPoLot))!.GetIndexes(),
            index => index.IsUnique && index.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "OrderPOId", "OrderLotId" }));
    }
}
