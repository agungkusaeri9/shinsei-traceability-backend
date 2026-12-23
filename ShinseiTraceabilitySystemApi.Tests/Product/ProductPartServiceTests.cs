using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;

namespace ShinseiTraceabilitySystemApi.Tests.ProductTests;

public class ProductPartServiceTests
{
    [Fact]
    public async Task UpdateAsync_UpdatesSingleRecordAndLeavesOtherPartsUnchanged()
    {
        await using var db = CreateDb();
        db.Products.Add(new Product { Id = 1, Name = "Product", Code = "P" });
        db.Parts.AddRange(
            new Part { Id = 1, Name = "A", Code = "A" },
            new Part { Id = 2, Name = "B", Code = "B" },
            new Part { Id = 3, Name = "C", Code = "C" });
        db.ProductParts.AddRange(
            new ProductPart { Id = 10, ProductId = 1, PartId = 1, Quantity = 2 },
            new ProductPart { Id = 11, ProductId = 1, PartId = 2, Quantity = 3 });
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var result = await service.UpdateAsync(10, new ProductPartUpdateDto
        {
            ProductId = 1, PartId = 3, Quantity = 7
        });

        Assert.NotNull(result);
        Assert.Equal(10, result.Id);
        Assert.Equal(3, result.PartId);
        Assert.Equal(7, (await db.ProductParts.FindAsync(10))!.Quantity);
        Assert.Equal(3, (await db.ProductParts.FindAsync(11))!.Quantity);
        Assert.Equal(2, await db.ProductParts.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_AddsListAndRejectsDuplicateParts()
    {
        await using var db = CreateDb();
        db.Products.Add(new Product { Id = 1, Name = "Product", Code = "P" });
        db.Parts.AddRange(new Part { Id = 1, Name = "A", Code = "A" },
            new Part { Id = 2, Name = "B", Code = "B" });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var input = new List<ProductPartCreateDto>
        {
            new() { ProductId = 1, PartId = 1, Quantity = 2 },
            new() { ProductId = 1, PartId = 2, Quantity = 3 }
        };

        Assert.Equal(2, (await service.CreateAsync(input)).Count);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(input));
        Assert.Equal(2, await db.ProductParts.CountAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(new()
        {
            input[0], input[0]
        }));
    }

    [Fact]
    public async Task UpdateAsync_InvalidPartDoesNotRemoveExistingParts()
    {
        await using var db = CreateDb();
        db.Products.Add(new Product { Id = 1, Name = "Product", Code = "P" });
        db.Parts.Add(new Part { Id = 1, Name = "A", Code = "A" });
        db.ProductParts.Add(new ProductPart { Id = 10, ProductId = 1, PartId = 1, Quantity = 2 });
        await db.SaveChangesAsync();
        var service = CreateService(db);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateAsync(10, new()
        {
            ProductId = 1, PartId = 999, Quantity = 1
        }));
        Assert.NotNull(await db.ProductParts.FindAsync(10));
    }

    [Theory]
    [InlineData("jet", false)]
    [InlineData("line", false)]
    [InlineData("machine", false)]
    [InlineData("line-null", false)]
    [InlineData("machine-null", false)]
    [InlineData("jet", true)]
    [InlineData("line", true)]
    [InlineData("machine", true)]
    public async Task CreateAsync_AllowsSamePartAtDistinctPositions(string difference, bool sameRequest)
    {
        await using var db = await CreatePositionDbAsync();
        var service = PositionService(db);
        var first = Position();
        var second = Position();
        second.Quantity = 3;
        switch (difference)
        {
            case "jet": second.JetNumber = 0; break;
            case "line": second.LineId = 5; break;
            case "machine": second.MachineId = 6; break;
            case "line-null": second.LineId = null; break;
            case "machine-null": second.MachineId = null; break;
        }
        if (sameRequest)
            await service.CreateAsync([first, second]);
        else
        {
            await service.CreateAsync([first]);
            await service.CreateAsync([second]);
        }
        Assert.Equal(2, await db.ProductParts.CountAsync());
        Assert.All(await db.ProductParts.ToListAsync(), part => Assert.Equal(1, part.PartId));
        Assert.Equal(5, await db.ProductParts.SumAsync(part => part.Quantity));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreateAsync_RejectsExactPositionDespiteDifferentQuantity(bool nullableRouting)
    {
        await using var db = await CreatePositionDbAsync();
        var service = PositionService(db);
        var first = Position();
        if (nullableRouting) first.LineId = first.MachineId = null;
        await service.CreateAsync([first]);
        var duplicate = Position();
        duplicate.LineId = first.LineId;
        duplicate.MachineId = first.MachineId;
        duplicate.Quantity = 99;
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync([duplicate]));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync([duplicate, duplicate]));
        Assert.Equal(2, (await db.ProductParts.SingleAsync()).Quantity);
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicatePositionWithinFreshBatchWithoutSavingAnyRows()
    {
        await using var db = await CreatePositionDbAsync();
        var first = Position();
        var second = Position();
        second.Quantity = 99;
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            PositionService(db).CreateAsync([first, second]));
        Assert.Equal("Duplicate product parts in request.", exception.Message);
        Assert.Empty(await db.ProductParts.ToListAsync());
    }

    [Fact]
    public async Task UpdateAsync_AllowsDistinctPositionButRejectsCollisionWithAnotherRow()
    {
        await using var db = await CreatePositionDbAsync();
        var service = PositionService(db);
        var second = Position();
        second.JetNumber = 11;
        var rows = await service.CreateAsync([Position(), second]);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(rows[1].Id, PositionUpdate()));
        var update = PositionUpdate();
        update.JetNumber = 12;
        var result = await service.UpdateAsync(rows[1].Id, update);
        Assert.Equal(12, result!.JetNumber);
        Assert.Equal(10, (await service.GetByIdAsync(rows[0].Id))!.JetNumber);
        Assert.Equal(2, await db.ProductParts.CountAsync());
    }

    [Theory]
    [InlineData("product")]
    [InlineData("part")]
    public async Task UpdateAsync_ProtectsUsedProductAndPartButAllowsQuantityChanges(string changed)
    {
        await using var db = await CreatePositionDbAsync();
        var service = PositionService(db);
        var row = Assert.Single(await service.CreateAsync([Position()]));
        db.Smts.Add(new ShinseiTraceabilitySystemApi.Domain.Entites.Smt
        {
            Id = 1, LotId = 1, PartBatchId = 1, ProductPartId = row.Id,
            UserId = 42, ProductSelect = string.Empty
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var changedPosition = PositionUpdate();
        switch (changed)
        {
            case "product": changedPosition.ProductId = 2; break;
            case "part": changedPosition.PartId = 2; break;
        }
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(row.Id, changedPosition));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteAsync(row.Id));
        var quantityUpdate = PositionUpdate();
        quantityUpdate.Quantity = 9;
        Assert.Equal(9, (await service.UpdateAsync(row.Id, quantityUpdate))!.Quantity);
        Assert.Equal(10, (await service.GetByIdAsync(row.Id))!.JetNumber);
    }

    [Theory]
    [InlineData("jet")]
    [InlineData("zero-jet")]
    [InlineData("line")]
    [InlineData("machine")]
    [InlineData("all")]
    public async Task UpdateAsync_CorrectsUsedRoutingAndPreservesSmtReference(string changed)
    {
        await using var db = await CreatePositionDbAsync();
        var service = PositionService(db);
        var id = await CreateUsedPositionAsync(db);
        var update = PositionUpdate();
        switch (changed)
        {
            case "jet": update.JetNumber = 99; break;
            case "zero-jet": update.JetNumber = 0; break;
            case "line": update.LineId = 5; break;
            case "machine": update.MachineId = 6; break;
            case "all": update.JetNumber = 99; update.LineId = 5; update.MachineId = 6; break;
        }

        var result = await service.UpdateAsync(id, update);

        Assert.Equal(id, result!.Id);
        Assert.Equal(update.JetNumber, result.JetNumber);
        Assert.Equal(update.LineId, result.LineId);
        Assert.Equal(update.MachineId, result.MachineId);
        db.ChangeTracker.Clear();
        var smt = await db.Smts.Include(record => record.ProductPart).SingleAsync();
        Assert.Equal(id, smt.ProductPartId);
        Assert.Equal(update.JetNumber, smt.ProductPart!.JetNumber);
        Assert.Equal(update.LineId, smt.ProductPart.LineId);
        Assert.Equal(update.MachineId, smt.ProductPart.MachineId);
        Assert.Equal(1, smt.PartBatchId);
        Assert.Equal(1, await db.ProductParts.CountAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteAsync(id));
    }

    [Theory]
    [InlineData("line", null)]
    [InlineData("line", 0)]
    [InlineData("line", -1)]
    [InlineData("machine", null)]
    [InlineData("machine", 0)]
    [InlineData("machine", -1)]
    public async Task UpdateAsync_RejectsIncompleteUsedRouting(string changed, int? value)
    {
        await using var db = await CreatePositionDbAsync();
        var id = await CreateUsedPositionAsync(db);
        var service = PositionService(db);
        var update = PositionUpdate();
        if (changed == "line") update.LineId = value;
        else update.MachineId = value;

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(id, update));

        Assert.Equal("Positions used by SMT require a valid line and machine.", exception.Message);
        var unchanged = await service.GetByIdAsync(id);
        Assert.Equal(3, unchanged!.LineId);
        Assert.Equal(4, unchanged.MachineId);
    }

    [Theory]
    [InlineData("line")]
    [InlineData("machine")]
    public async Task UpdateAsync_RejectsMissingMasterForUsedPosition(string changed)
    {
        await using var db = await CreatePositionDbAsync();
        var id = await CreateUsedPositionAsync(db);
        var service = PositionService(db);
        var update = PositionUpdate();
        if (changed == "line") update.LineId = 999;
        else update.MachineId = 999;

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateAsync(id, update));

        var unchanged = await service.GetByIdAsync(id);
        Assert.Equal(3, unchanged!.LineId);
        Assert.Equal(4, unchanged.MachineId);
    }

    [Fact]
    public async Task UpdateAsync_RejectsUsedPositionCollisionWithoutChangingRouting()
    {
        await using var db = await CreatePositionDbAsync();
        var id = await CreateUsedPositionAsync(db);
        var service = PositionService(db);
        var other = Position();
        other.JetNumber = 11;
        await service.CreateAsync([other]);
        var update = PositionUpdate();
        update.JetNumber = 11;

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(id, update));

        db.ChangeTracker.Clear();
        var smt = await db.Smts.Include(record => record.ProductPart).SingleAsync();
        Assert.Equal(id, smt.ProductPartId);
        Assert.Equal(10, smt.ProductPart!.JetNumber);
    }

    [Fact]
    public async Task UpdateAsync_RejectsNegativeJetNumberForUsedPosition()
    {
        await using var db = await CreatePositionDbAsync();
        var id = await CreateUsedPositionAsync(db);
        var service = PositionService(db);
        var update = PositionUpdate();
        update.JetNumber = -1;

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateAsync(id, update));

        Assert.Equal(10, (await service.GetByIdAsync(id))!.JetNumber);
    }

    private static async Task<int> CreateUsedPositionAsync(AppDbContext db)
    {
        var row = Assert.Single(await PositionService(db).CreateAsync([Position()]));
        db.Smts.Add(new ShinseiTraceabilitySystemApi.Domain.Entites.Smt
        {
            Id = 1, LotId = 1, PartBatchId = 1, ProductPartId = row.Id,
            UserId = 42, ProductSelect = string.Empty
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return row.Id;
    }

    [Fact]
    public async Task CreateAsync_RejectsNegativeJetNumberBeforeSaving()
    {
        await using var db = await CreatePositionDbAsync();
        var input = Position();
        input.JetNumber = -1;
        await Assert.ThrowsAsync<ArgumentException>(() => PositionService(db).CreateAsync([input]));
        Assert.Empty(await db.ProductParts.ToListAsync());
    }

    private static ProductPartCreateDto Position() => new()
    {
        ProductId = 1, PartId = 1, Quantity = 2, JetNumber = 10, LineId = 3, MachineId = 4
    };

    private static ProductPartUpdateDto PositionUpdate() => new()
    {
        ProductId = 1, PartId = 1, Quantity = 2, JetNumber = 10, LineId = 3, MachineId = 4
    };

    private static async Task<AppDbContext> CreatePositionDbAsync()
    {
        var db = CreateDb();
        db.Products.AddRange(new Product { Id = 1, Name = "Product", Code = "P" },
            new Product { Id = 2, Name = "Other product", Code = "P2" });
        db.Parts.AddRange(new Part { Id = 1, Name = "Part", Code = "PART" },
            new Part { Id = 2, Name = "Other part", Code = "PART2" });
        db.Lines.AddRange(new Line { Id = 3, Name = "Line 3" }, new Line { Id = 5, Name = "Line 5" });
        db.Machines.AddRange(new Machine { Id = 4, Name = "Machine 4" }, new Machine { Id = 6, Name = "Machine 6" });
        await db.SaveChangesAsync();
        return db;
    }

    private static ProductPartService PositionService(AppDbContext db) => new(
        new ProductPartRepository(db), new ProductRepository(db), new PartRepository(db),
        new LineRepository(db), new MachineRepository(db), db);

    private static AppDbContext CreateDb() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options);

    private static ProductPartService CreateService(AppDbContext db) => new(
        new ProductPartRepository(db), new ProductRepository(db), new PartRepository(db),
        new Mock<ILineRepository>(MockBehavior.Strict).Object,
        new Mock<IMachineRepository>(MockBehavior.Strict).Object, db);
}
