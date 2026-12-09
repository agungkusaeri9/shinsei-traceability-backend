using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using ShinseiTraceabilitySystemApi.Application.Mappers;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Migrations;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Tests.Orders;

public class OrderLotProductTests
{
    [Fact]
    public async Task LotProducts_KeepIndependentQuantitiesAndOrderProductOwnership()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new AppDbContext(options);
        var lot = new OrderLot { LotNumber = "LOT-1" };
        var first = new OrderLotProduct
        {
            OrderLot = lot, Quantity = 100,
            Product = new Product { Name = "Product A", Code = "A" }
        };
        var second = new OrderLotProduct
        {
            OrderLot = lot, Quantity = 250,
            Product = new Product { Name = "Product B", Code = "B" }
        };
        var poLot = new OrderPoLot { OrderLot = lot, OrderPO = new OrderPO { PONumber = "PO-1" } };
        context.Orders.AddRange(
            new Order { OrderNumber = "ORD-A", OrderType = "PRODUCT", OrderPoLot = poLot, OrderLotProduct = first },
            new Order { OrderNumber = "ORD-B", OrderType = "PRODUCT", OrderPoLot = poLot, OrderLotProduct = second });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var savedLot = await context.OrderLots.Include(item => item.OrderLotProducts).SingleAsync();
        var orders = await context.Orders.Include(order => order.OrderLotProduct!.Product)
            .OrderBy(order => order.OrderNumber).ToListAsync();

        Assert.Equal(2, savedLot.OrderLotProducts.Count);
        Assert.Equal(new int?[] { 100, 250 }, orders.Select(order => order.OrderLotProduct!.Quantity));
        Assert.Equal(new[] { "A", "B" }, orders.Select(order => order.OrderLotProduct!.Product.Code));
        Assert.Equal(new[] { 100, 250 }, orders.Select(order => OrderMapper.ToOrderDto(order).LotQuantity));
        Assert.Equal(new[] { "A", "B" }, orders.Select(order => OrderMapper.ToOrderDto(order).Product!.Code));
        Assert.Contains(context.Model.FindEntityType(typeof(OrderLotProduct))!.GetIndexes(),
            index => index.IsUnique && index.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "OrderLotId", "ProductId" }));
        Assert.Null(context.Model.FindEntityType(typeof(Order))!.FindProperty("ProductId"));
        Assert.Null(context.Model.FindEntityType(typeof(OrderLot))!.FindProperty("LotQuantity"));
    }

    [Fact]
    public void ProductlessOrder_StillMapsWithoutProductOrQuantity()
    {
        var dto = OrderMapper.ToOrderDto(new Order { OrderNumber = "PART-ORDER", OrderType = "PART" });

        Assert.Null(dto.Product);
        Assert.Equal(0, dto.LotQuantity);
    }

    [Fact]
    public void MaterialFeeding_MapsQuantityFromTheOrdersLotProduct()
    {
        var feeding = new MaterialFeeding
        {
            Order = new Order
            {
                OrderLotProduct = new OrderLotProduct
                {
                    Quantity = 250,
                    Product = new Product { Id = 20, Name = "Product B", Code = "B" }
                }
            }
        };

        var dto = MaterialFeedingMapper.ToMaterialFeedingDto(feeding);

        Assert.Equal(250, dto.Order!.LotQuantity);
        Assert.Equal(20, dto.Order.Product!.Id);
    }

    [Fact]
    public void FinalMigration_ValidatesAndBackfillsBeforeDroppingOriginalColumns()
    {
        var operations = new MoveOrderProductToLotProduct().UpOperations.ToList();
        var addReference = operations.FindIndex(operation => operation is AddColumnOperation column &&
            column.Table == "orders" && column.Name == "OrderLotProductId");
        var backfill = operations.FindIndex(operation => operation is SqlOperation sql &&
            sql.Sql.Contains("SET orders.OrderLotProductId = reference.Id"));
        var dropProduct = operations.FindIndex(operation => operation is DropColumnOperation column &&
            column.Table == "orders" && column.Name == "ProductId");
        var dropQuantity = operations.FindIndex(operation => operation is DropColumnOperation column &&
            column.Table == "order_lot" && column.Name == "LotQuantity");

        Assert.True(addReference > 0);
        Assert.Equal(2, operations.Take(addReference).OfType<SqlOperation>()
            .Count(operation => operation.Sql.Contains("INSERT INTO lot_product_migration_validation")));
        Assert.True(backfill > addReference);
        Assert.True(dropProduct > backfill);
        Assert.True(dropQuantity > backfill);
        Assert.DoesNotContain(operations, operation => operation is RenameColumnOperation);
    }

    [Fact]
    public void FirstMigration_DoesNotGuessQuantitiesForMultiProductLots()
    {
        var sql = Assert.Single(new AddOrderLotProducts().UpOperations.OfType<SqlOperation>()).Sql;

        Assert.Contains("CASE WHEN counts.ProductCount = 1 THEN lot.LotQuantity ELSE NULL END", sql);
        Assert.Contains("SELECT DISTINCT reference.OrderLotId, orders.ProductId", sql);
    }
}
