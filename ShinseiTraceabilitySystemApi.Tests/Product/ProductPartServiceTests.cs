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

    private static AppDbContext CreateDb() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options);

    private static ProductPartService CreateService(AppDbContext db) => new(
        new ProductPartRepository(db), new ProductRepository(db), new PartRepository(db),
        new Mock<ILineRepository>(MockBehavior.Strict).Object,
        new Mock<IMachineRepository>(MockBehavior.Strict).Object, db);
}
