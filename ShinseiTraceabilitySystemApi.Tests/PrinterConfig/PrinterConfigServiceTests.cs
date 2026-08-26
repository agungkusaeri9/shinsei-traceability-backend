using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Extentions;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.PrinterConfig;

public class PrinterConfigServiceTests
{
    private static PrinterConfigService CreateSut(Mock<IPrinterConfigRepository> repoMock)
    {
        return new PrinterConfigService(repoMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var repoMock = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        var sut = CreateSut(repoMock);

        var filter = new PrinterConfigFilter { Page = 2, Limit = 5, Search = "A" };
        var entities = new List<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig>
        {
            new() { Id = 10, IP = "192.168.1.10", Area = "Area A" },
            new() { Id = 11, IP = "192.168.1.11", Area = "Area B" }
        };
        var repoResult = new PaginatedList<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig>(entities, page: 2, limit: 5, totalPages: 3, total: 12);

        repoMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig, bool>>?>(),
                It.IsAny<Func<IQueryable<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig>, IOrderedQueryable<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig>>?>(),
                It.IsAny<string>()))
            .ReturnsAsync(repoResult);

        var result = await sut.GetAllAsync(filter);

        Assert.NotNull(result);
        Assert.Equal(2, result.Page);
        Assert.Equal(5, result.Limit);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(12, result.Total);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(10, result.Items[0].Id);
        Assert.Equal("192.168.1.10", result.Items[0].IP);
        Assert.Equal("Area A", result.Items[0].Area);

        repoMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllWithoutPagination_WhenRepositoryReturnsData_ReturnsMappedList()
    {
        var repoMock = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        var sut = CreateSut(repoMock);

        var filter = new PrinterConfigFilter();
        var entities = new List<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig>
        {
            new() { Id = 1, IP = "192.168.1.1", Area = "Area A" },
            new() { Id = 2, IP = "192.168.1.2", Area = "Area B" }
        };

        repoMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig, bool>>?>(),
                It.IsAny<Func<IQueryable<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig>, IOrderedQueryable<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig>>?>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(entities);

        var result = await sut.GetAllWithoutPagination(filter);

        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.Equal(1, result[0].Id);
        Assert.Equal("192.168.1.1", result[0].IP);
        Assert.Equal("Area A", result[0].Area);

        repoMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenNoDuplicate_CreatesAndReturnsDto()
    {
        var repoMock = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        var sut = CreateSut(repoMock);

        var dto = new PrinterConfigCreateDto { IP = "192.168.1.99", Area = "Area X" };
        var saved = new ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig { Id = 123, IP = "192.168.1.99", Area = "Area X" };

        repoMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig?)null);

        repoMock
            .Setup(r => r.AddAsync(It.Is<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig>(x => x.IP == "192.168.1.99" && x.Area == "Area X")))
            .ReturnsAsync(saved);

        var result = await sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(123, result.Id);
        Assert.Equal("192.168.1.99", result.IP);
        Assert.Equal("Area X", result.Area);

        repoMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenDuplicateAreaExists_ThrowsConflictException()
    {
        var repoMock = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        var sut = CreateSut(repoMock);

        var dto = new PrinterConfigCreateDto { IP = "192.168.1.99", Area = "Area X" };
        var existing = new ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig { Id = 1, IP = "192.168.1.1", Area = "Area X" };

        repoMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        var ex = await Assert.ThrowsAsync<ConflictException>(() => sut.CreateAsync(dto));
        Assert.Equal("Printer config for this area already exists.", ex.Message);

        repoMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsMappedDto()
    {
        var repoMock = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        var sut = CreateSut(repoMock);

        var entity = new ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig { Id = 5, IP = "192.168.1.5", Area = "Area 5" };

        repoMock
            .Setup(r => r.GetByIdAsync(5))
            .ReturnsAsync(entity);

        var result = await sut.GetByIdAsync(5);

        Assert.NotNull(result);
        Assert.Equal(5, result.Id);
        Assert.Equal("192.168.1.5", result.IP);
        Assert.Equal("Area 5", result.Area);

        repoMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var repoMock = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        var sut = CreateSut(repoMock);

        repoMock
            .Setup(r => r.GetByIdAsync(999))
            .ReturnsAsync((ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(999));
        Assert.Equal("Printer config not found.", ex.Message);

        repoMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var repoMock = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        var sut = CreateSut(repoMock);

        repoMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync((ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig?)null);

        var dto = new PrinterConfigUpdateDto { IP = "192.168.1.20", Area = "New Area" };

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("Printer config not found.", ex.Message);

        repoMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenDuplicateAreaExists_ThrowsInvalidOperationException()
    {
        var repoMock = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        var sut = CreateSut(repoMock);

        var existing = new ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig { Id = 10, IP = "192.168.1.10", Area = "Old Area", UpdatedAt = DateTime.UtcNow.AddDays(-1) };
        var duplicate = new ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig { Id = 11, IP = "192.168.1.11", Area = "New Area" };
        var dto = new PrinterConfigUpdateDto { IP = "192.168.1.20", Area = "New Area" };

        repoMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        repoMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(duplicate);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("Printer config for this area already exists.", ex.Message);

        repoMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenValid_UpdatesAndReturnsDtoWithUpdatedAtSet()
    {
        var repoMock = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        var sut = CreateSut(repoMock);

        var existing = new ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig { Id = 10, IP = "192.168.1.10", Area = "Old Area", UpdatedAt = DateTime.UtcNow.AddDays(-1) };
        var dto = new PrinterConfigUpdateDto { IP = "192.168.1.20", Area = "New Area" };

        repoMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        repoMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig?)null);

        repoMock
            .Setup(r => r.UpdateAsync(It.Is<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig>(x =>
                x.Id == 10 &&
                x.IP == "192.168.1.20" &&
                x.Area == "New Area" &&
                x.UpdatedAt != default)))
            .ReturnsAsync((ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig r) => r);

        var before = DateTime.UtcNow;
        var result = await sut.UpdateAsync(10, dto);
        var after = DateTime.UtcNow;

        Assert.NotNull(result);
        Assert.Equal(10, result!.Id);
        Assert.Equal("192.168.1.20", result.IP);
        Assert.Equal("New Area", result.Area);
        Assert.NotNull(result.UpdatedAt);
        Assert.InRange(result.UpdatedAt!.Value, before.AddSeconds(-1), after.AddSeconds(1));

        repoMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var repoMock = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        var sut = CreateSut(repoMock);

        repoMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync((ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.DeleteAsync(10));
        Assert.Equal("Printer config not found.", ex.Message);

        repoMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenValid_Deletes()
    {
        var repoMock = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        var sut = CreateSut(repoMock);

        var existing = new ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig { Id = 10, IP = "192.168.1.10", Area = "Area 10" };

        repoMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        repoMock
            .Setup(r => r.DeleteAsync(existing))
            .Returns(Task.CompletedTask);

        await sut.DeleteAsync(10);

        repoMock.VerifyAll();
    }
}
