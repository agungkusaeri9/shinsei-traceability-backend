using System.Linq.Expressions;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;

namespace ShinseiTraceabilitySystemApi.Tests.OrderPOTests;

public class OrderPOServiceTests
{
    [Fact]
    public async Task SearchAsync_ReturnsMatchingPOsWithUndeliveredOrders()
    {
        var repository = new Mock<IGenericRepository<OrderPO>>(MockBehavior.Strict);
        var activePO = new OrderPO
        {
            Id = 1,
            PONumber = "PO-001",
            Orders =
            [
                new Order { Id = 1, Status = OrderStatus.Created }
            ]
        };
        var deliveredPO = new OrderPO
        {
            Id = 2,
            PONumber = "PO-001-DELIVERED",
            Orders =
            [
                new Order { Id = 2, Status = OrderStatus.OrderDelivered }
            ]
        };
        var pagedResult = new PaginatedList<OrderPO>(
            [activePO],
            page: 1,
            limit: 20,
            totalPages: 1,
            total: 1);

        repository
            .Setup(repo => repo.GetPagedAsync(
                1,
                20,
                It.Is<Expression<Func<OrderPO, bool>>>(predicate =>
                    predicate.Compile()(activePO) &&
                    !predicate.Compile()(deliveredPO)),
                It.IsAny<Func<IQueryable<OrderPO>, IOrderedQueryable<OrderPO>>>(),
                It.IsAny<string>()))
            .ReturnsAsync(pagedResult);

        var service = new OrderPOService(repository.Object);

        var result = await service.SearchAsync("PO-001", 1, 20);

        var item = Assert.Single(result.Items);
        Assert.Equal(activePO.Id, item.Id);
        Assert.Equal(activePO.PONumber, item.PONumber);
        Assert.Equal(1, result.Total);
    }
}
