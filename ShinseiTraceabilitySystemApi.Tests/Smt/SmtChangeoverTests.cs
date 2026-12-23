using System.Linq.Expressions;
using System.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

namespace ShinseiTraceabilitySystemApi.Tests.SmtTests;

public class SmtChangeoverTests
{
    private readonly Mock<ISmtRepository> _smtRepository = new(MockBehavior.Strict);
    private readonly Mock<IOrderRepository> _orderRepository = new(MockBehavior.Strict);
    private readonly Mock<IPartBatchRepository> _batchRepository = new(MockBehavior.Strict);
    private readonly Mock<IPartHistoryService> _historyService = new(MockBehavior.Strict);
    private readonly List<Smt> _existingSmts = [];
    private readonly List<Order> _orders = [];
    private readonly Order _previousOrder;
    private readonly List<PartHistoryCreateDto> _histories = [];
    private readonly PartBatch _incomingBatch = new() { Id = 2, PartId = 11, StkNumber = "STK-NEW" };
    private readonly Order _incomingOrder;
    private readonly Smt _previousSmt;
    private readonly SmtService _service;

    public SmtChangeoverTests()
    {
        _incomingOrder = CreateOrder(20, "LOT-NEW", _incomingBatch);
        _orders.Add(_incomingOrder);
        var previousBatch = new PartBatch
        {
            Id = 1,
            PartId = 11,
            StkNumber = "STK-OLD",
            PartHistories = [new PartHistory { Id = 1, AreaId = 3, Action = PartBatchHistoryAction.Register }]
        };
        _previousOrder = CreateOrder(10, "LOT-OLD", previousBatch);
        _orders.Add(_previousOrder);
        _previousSmt = new Smt
        {
            Id = 1,
            LotId = _previousOrder.OrderPoLot.OrderLotId,
            Lot = _previousOrder.OrderPoLot.OrderLot,
            PartBatchId = previousBatch.Id,
            PartBatch = previousBatch,
            UserId = 42,
            ProductSelect = string.Empty
        };
        _existingSmts.Add(_previousSmt);

        _smtRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<Smt, bool>>>(),
                It.IsAny<Func<IQueryable<Smt>, IOrderedQueryable<Smt>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<Smt, bool>> predicate,
                Func<IQueryable<Smt>, IOrderedQueryable<Smt>> orderBy, string includes, bool tracking) =>
                _existingSmts.Where(predicate.Compile()).ToList());
        _smtRepository.Setup(repo => repo.AddAsync(It.IsAny<Smt>()))
            .ReturnsAsync((Smt smt) => smt);
        _orderRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<Order, bool>> predicate,
                Func<IQueryable<Order>, IOrderedQueryable<Order>> orderBy, string includes, bool tracking) =>
                _orders.Where(predicate.Compile()).ToList());
        _orderRepository.Setup(repo => repo.UpdateAsync(_incomingOrder)).ReturnsAsync(_incomingOrder);
        _batchRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                "PartHistories", It.IsAny<bool>()))
            .ReturnsAsync([_incomingBatch]);
        _historyService.Setup(service => service.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()))
            .Callback<PartHistoryCreateDto>(history => _histories.Add(history))
            .ReturnsAsync(new PartHistoryDto());

        _service = new SmtService(
            _smtRepository.Object, _orderRepository.Object, _batchRepository.Object, _historyService.Object,
            new Mock<IPrinterService>(MockBehavior.Strict).Object,
            new Mock<IPrinterConfigRepository>(MockBehavior.Strict).Object,
            Mock.Of<ICurrentUserService>(user => user.UserId == 42), NullLogger<SmtService>.Instance);
    }

    private static Order CreateOrder(int id, string lotNumber, PartBatch batch)
    {
        return new Order
        {
            Id = id,
            OrderLotProduct = new OrderLotProduct
            {
                ProductId = 100,
                Product = new Product
                {
                    Id = 100,
                    ProductParts = [new ProductPart { Id = 55, ProductId = 100, PartId = 11, JetNumber = 12, LineId = 3, MachineId = 4 }]
                }
            },
            OrderPoLot = new OrderPoLot
            {
                OrderLotId = id,
                OrderLot = new OrderLot { Id = id, LotNumber = lotNumber }
            },
            OrderParts =
            [
                new OrderParts
                {
                    PartId = batch.PartId,
                    LineId = 3,
                    MachineId = 4,
                    OrderPartStks = [new OrderPartStk { PartBatchId = batch.Id }]
                }
            ],
            Status = OrderStatus.Created
        };
    }

    [Fact]
    public async Task CreateAsync_UsesSelectedAlternatePositionInsteadOfLegacyOrderRouting()
    {
        _incomingOrder.OrderLotProduct!.Product.ProductParts.Add(
            new ProductPart { Id = 56, ProductId = 100, PartId = 11, JetNumber = 99, LineId = 5, MachineId = 6 });
        var response = Assert.Single(await _service.CreateAsync(new SmtRegisterDto
        {
            LotNumber = "LOT-NEW", ProductId = 100,
            Items = [new() { PartBatchId = _incomingBatch.Id, ProductPartId = 56 }]
        }));
        Assert.Equal(56, response.ProductPartId);
        Assert.Equal(PartBatchHistoryAction.Register, Assert.Single(_histories).Action);
        _smtRepository.Verify(repo => repo.AddAsync(It.Is<Smt>(smt => smt.ProductPartId == 56)), Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreateAsync_UsesRecordedPreviousPositionInsteadOfCurrentOrderRouting(bool samePosition)
    {
        _previousSmt.ProductPartId = 80;
        _previousSmt.ProductPart = new ProductPart
        {
            Id = 80, ProductId = 100, PartId = 11,
            LineId = 3, MachineId = 4, JetNumber = samePosition ? 12 : 99
        };
        _previousOrder.OrderLotProduct!.Product.ProductParts.Clear();
        await RegisterAsync();
        Assert.Equal(samePosition ? 1 : 0, _histories.Count(h => h.Action == PartBatchHistoryAction.Finish));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(999)]
    public async Task CreateAsync_RejectsMissingOrUnknownPositionWithoutWriting(int productPartId)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(new SmtRegisterDto
        {
            LotNumber = "LOT-NEW", ProductId = 100,
            Items = [new() { PartBatchId = _incomingBatch.Id, ProductPartId = productPartId }]
        }));
        Assert.Empty(_histories);
        _smtRepository.Verify(repo => repo.AddAsync(It.IsAny<Smt>()), Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreateAsync_RejectsPositionForAnotherProductOrPart(bool wrongProduct)
    {
        _incomingOrder.OrderLotProduct!.Product.ProductParts.Add(new ProductPart
        {
            Id = 56, ProductId = wrongProduct ? 200 : 100, PartId = wrongProduct ? 11 : 22,
            LineId = 3, MachineId = 4, JetNumber = 12
        });
        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(new SmtRegisterDto
        {
            LotNumber = "LOT-NEW", ProductId = 100,
            Items = [new() { PartBatchId = _incomingBatch.Id, ProductPartId = 56 }]
        }));
        Assert.Empty(_histories);
        _smtRepository.Verify(repo => repo.AddAsync(It.IsAny<Smt>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicateStkBeforeRepositoryAccess()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(new SmtRegisterDto
        {
            LotNumber = "LOT-NEW", ProductId = 100,
            Items = [new() { PartBatchId = 2, ProductPartId = 55 }, new() { PartBatchId = 2, ProductPartId = 56 }]
        }));
        _smtRepository.VerifyNoOtherCalls();
        _orderRepository.VerifyNoOtherCalls();
        _batchRepository.VerifyNoOtherCalls();
        _historyService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateAsync_AllowsSamePartAtDifferentPositionsWithoutChangingRequirements()
    {
        var secondBatch = new PartBatch { Id = 3, PartId = 11, StkNumber = "STK-SECOND" };
        _incomingOrder.OrderLotProduct!.Product.ProductParts.Add(
            new ProductPart { Id = 56, ProductId = 100, PartId = 11, JetNumber = 99, LineId = 3, MachineId = 4 });
        var requirement = _incomingOrder.OrderParts.Single();
        requirement.PartCount = requirement.Deficit = 500;
        _batchRepository.Setup(repo => repo.GetAllAsync(
            It.IsAny<Expression<Func<PartBatch, bool>>>(),
            It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
            "PartHistories", It.IsAny<bool>())).ReturnsAsync([_incomingBatch, secondBatch]);

        var result = await _service.CreateAsync(new SmtRegisterDto
        {
            LotNumber = "LOT-NEW", ProductId = 100,
            Items = [new() { PartBatchId = 2, ProductPartId = 55 }, new() { PartBatchId = 3, ProductPartId = 56 }]
        });
        Assert.Equal(new int?[] { 55, 56 }, result.Select(r => r.ProductPartId));
        Assert.Equal(2, requirement.OrderPartStks.Count);
        Assert.Equal(500, requirement.PartCount);
        Assert.Equal(500, requirement.Deficit);
        _orderRepository.Verify(repo => repo.UpdateAsync(_incomingOrder), Times.Once);
    }

    private Task<List<SmtResponseDto>> RegisterAsync() => _service.CreateAsync(new SmtRegisterDto
    {
        LotNumber = "LOT-NEW",
        ProductId = 100,
        Items = [new() { PartBatchId = _incomingBatch.Id, ProductPartId = 55 }]
    });

    [Theory]
    [InlineData("LOT-OLD")]
    [InlineData("LOT-NEW")]
    public async Task CreateAsync_ReplacesActiveStkRegardlessOfLot(string previousLot)
    {
        if (previousLot == "LOT-NEW")
        {
            _previousOrder.OrderPoLot = _incomingOrder.OrderPoLot;
            _previousSmt.LotId = _incomingOrder.OrderPoLot.OrderLotId;
            _previousSmt.Lot = _incomingOrder.OrderPoLot.OrderLot;
            _orderRepository.Setup(repo => repo.UpdateAsync(_previousOrder)).ReturnsAsync(_previousOrder);
        }

        var response = Assert.Single(await RegisterAsync());

        Assert.Equal("LOT-NEW", response.LotNumber);
        Assert.Equal(_incomingOrder.OrderPoLot.OrderLotId, response.LotId);
        _smtRepository.Verify(repo => repo.AddAsync(It.Is<Smt>(smt =>
            smt.LotId == _incomingOrder.OrderPoLot.OrderLotId)), Times.Once);
        Assert.Collection(_histories,
            history =>
            {
                Assert.Equal("STK-OLD", history.StkNumber);
                Assert.Equal(3, history.AreaId);
                Assert.Equal(PartBatchHistoryAction.Finish, history.Action);
            },
            history =>
            {
                Assert.Equal("STK-NEW", history.StkNumber);
                Assert.Equal(3, history.AreaId);
                Assert.Equal(PartBatchHistoryAction.Register, history.Action);
            });
        Assert.Equal(OrderStatus.SmtRegister, _incomingOrder.Status);
        Assert.Equal(previousLot == "LOT-NEW" ? OrderStatus.SmtRegister : OrderStatus.Created,
            _previousOrder.Status);
    }

    [Theory]
    [InlineData(3, PartBatchHistoryAction.Finish)]
    [InlineData(3, PartBatchHistoryAction.Acceptance)]
    [InlineData(4, PartBatchHistoryAction.Register)]
    [InlineData(5, PartBatchHistoryAction.Delivered)]
    public async Task CreateAsync_DoesNotFinishInactiveOrDownstreamStk(int areaId, PartBatchHistoryAction action)
    {
        _previousSmt.PartBatch!.PartHistories.Add(new PartHistory { Id = 2, AreaId = areaId, Action = action });

        await RegisterAsync();

        Assert.Equal(PartBatchHistoryAction.Register, Assert.Single(_histories).Action);
    }

    [Theory]
    [InlineData("product")]
    [InlineData("part")]
    [InlineData("jet")]
    [InlineData("line")]
    [InlineData("machine")]
    public async Task CreateAsync_DoesNotReplaceAnotherPosition(string difference)
    {
        var order = _previousOrder;
        var requirement = Assert.Single(order.OrderParts);
        var bomPart = Assert.Single(order.OrderLotProduct!.Product.ProductParts);
        switch (difference)
        {
            case "product": order.OrderLotProduct!.ProductId = 200; break;
            case "part": _previousSmt.PartBatch!.PartId = 22; break;
            case "jet": bomPart.JetNumber = 99; break;
            case "line": requirement.LineId = bomPart.LineId = 9; break;
            case "machine": requirement.MachineId = bomPart.MachineId = 9; break;
        }

        await RegisterAsync();

        Assert.Equal(PartBatchHistoryAction.Register, Assert.Single(_histories).Action);
    }

    [Fact]
    public async Task CreateAsync_DoesNotFinishTheSameStkRegisteredForAnotherLot()
    {
        _previousSmt.PartBatchId = _incomingBatch.Id;
        _previousSmt.PartBatch = _incomingBatch;

        await RegisterAsync();

        Assert.Equal(PartBatchHistoryAction.Register, Assert.Single(_histories).Action);
    }

    [Fact]
    public async Task CreateAsync_SelectsExplicitPositionWhenPartHasSeveralPositions()
    {
        var requirement = Assert.Single(_incomingOrder.OrderParts);
        requirement.LineId = null;
        requirement.MachineId = null;
        _incomingOrder.OrderLotProduct!.Product.ProductParts.Add(
            new ProductPart { Id = 56, ProductId = 100, PartId = 11, JetNumber = 13, LineId = 5, MachineId = 6 });

        var response = Assert.Single(await RegisterAsync());

        Assert.Equal(55, response.ProductPartId);
        _smtRepository.Verify(repo => repo.AddAsync(It.Is<Smt>(smt => smt.ProductPartId == 55)), Times.Once);
        Assert.Contains(_histories, history => history.Action == PartBatchHistoryAction.Finish);
    }

    [Theory]
    [InlineData("product")]
    [InlineData("line")]
    [InlineData("machine")]
    public async Task CreateAsync_RejectsMissingProductOrRoutingBeforeWriting(string missing)
    {
        var requirement = Assert.Single(_incomingOrder.OrderParts);
        var bomPart = Assert.Single(_incomingOrder.OrderLotProduct!.Product.ProductParts);
        switch (missing)
        {
            case "product": _incomingOrder.OrderLotProduct = null; break;
            case "line": requirement.LineId = bomPart.LineId = null; break;
            case "machine": requirement.MachineId = bomPart.MachineId = null; break;
        }

        if (missing == "product")
            await Assert.ThrowsAsync<KeyNotFoundException>(RegisterAsync);
        else
            await Assert.ThrowsAsync<InvalidOperationException>(RegisterAsync);

        Assert.Empty(_histories);
        _smtRepository.Verify(repo => repo.AddAsync(It.IsAny<Smt>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_PreservesPartialOrderStatus()
    {
        _incomingOrder.Status = OrderStatus.Partial;
        Assert.Single(_incomingOrder.OrderParts).OrderPartStks.Clear();

        await RegisterAsync();

        Assert.Equal(OrderStatus.Partial, _incomingOrder.Status);
        Assert.Equal(_incomingBatch.Id, Assert.Single(Assert.Single(_incomingOrder.OrderParts).OrderPartStks).PartBatchId);
        _orderRepository.Verify(repo => repo.UpdateAsync(_incomingOrder), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_UpdatesMatchingPartOrdersWithoutRequiringAssignments()
    {
        var incomingRequirement = Assert.Single(_incomingOrder.OrderParts);
        incomingRequirement.PartCount = 250;
        incomingRequirement.Deficit = 100;
        var existingLink = Assert.Single(incomingRequirement.OrderPartStks);
        var unrelatedRequirement = new OrderParts { Id = 9, PartId = 22, Deficit = 300 };
        _incomingOrder.OrderParts.Add(unrelatedRequirement);
        var sharedOrder = CreateOrder(30, "LOT-NEW", _incomingBatch);
        sharedOrder.OrderPoLot = _incomingOrder.OrderPoLot;
        Assert.Single(sharedOrder.OrderParts).OrderPartStks.Clear();
        _orders.Add(sharedOrder);
        _orderRepository.Setup(repo => repo.UpdateAsync(sharedOrder)).ReturnsAsync(sharedOrder);
        var unrelatedOrder = CreateOrder(40, "LOT-NEW", new PartBatch { Id = 99, PartId = 22 });
        unrelatedOrder.OrderPoLot = _incomingOrder.OrderPoLot;
        _orders.Add(unrelatedOrder);

        var result = Assert.Single(await RegisterAsync());

        Assert.Equal(_incomingOrder.OrderPoLot.OrderLotId, result.LotId);
        Assert.Equal(OrderStatus.SmtRegister, _incomingOrder.Status);
        Assert.Equal(OrderStatus.SmtRegister, sharedOrder.Status);
        Assert.Equal(OrderStatus.Created, unrelatedOrder.Status);
        Assert.Same(existingLink, Assert.Single(incomingRequirement.OrderPartStks));
        Assert.Equal(_incomingBatch.Id, Assert.Single(Assert.Single(sharedOrder.OrderParts).OrderPartStks).PartBatchId);
        Assert.Empty(unrelatedRequirement.OrderPartStks);
        Assert.Equal(250, incomingRequirement.PartCount);
        Assert.Equal(100, incomingRequirement.Deficit);
        Assert.Equal(300, unrelatedRequirement.Deficit);
        Assert.Equal(1, Assert.Single(Assert.Single(_previousOrder.OrderParts).OrderPartStks).PartBatchId);
        _orderRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Order>()), Times.Exactly(2));
    }

    [Fact]
    public async Task CreateAsync_IgnoresOtherProductsAndProductlessOrdersWithinTheLot()
    {
        var otherProductOrder = CreateOrder(30, "LOT-NEW", _incomingBatch);
        otherProductOrder.OrderPoLot = _incomingOrder.OrderPoLot;
        otherProductOrder.OrderLotProduct!.ProductId = 200;
        otherProductOrder.OrderLotProduct.Product.Id = 200;
        Assert.Single(otherProductOrder.OrderParts).OrderPartStks.Clear();
        _orders.Add(otherProductOrder);
        var productlessOrder = CreateOrder(40, "LOT-NEW", _incomingBatch);
        productlessOrder.OrderPoLot = _incomingOrder.OrderPoLot;
        productlessOrder.OrderLotProduct = null;
        Assert.Single(productlessOrder.OrderParts).OrderPartStks.Clear();
        _orders.Add(productlessOrder);

        var response = Assert.Single(await RegisterAsync());

        Assert.Equal(_incomingOrder.OrderPoLot.OrderLotId, response.LotId);
        Assert.Equal(OrderStatus.SmtRegister, _incomingOrder.Status);
        Assert.Equal(OrderStatus.Created, otherProductOrder.Status);
        Assert.Equal(OrderStatus.Created, productlessOrder.Status);
        Assert.Empty(Assert.Single(otherProductOrder.OrderParts).OrderPartStks);
        Assert.Empty(Assert.Single(productlessOrder.OrderParts).OrderPartStks);
        _orderRepository.Verify(repo => repo.UpdateAsync(_incomingOrder), Times.Once);
        _orderRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Order>()), Times.Once);
        Assert.Collection(_histories,
            history => Assert.Equal(PartBatchHistoryAction.Finish, history.Action),
            history => Assert.Equal(PartBatchHistoryAction.Register, history.Action));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreateAsync_RejectsInvalidProductIdBeforeRepositoryAccess(int productId)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(new SmtRegisterDto
        {
            LotNumber = "LOT-NEW", ProductId = productId,
            Items = [new() { PartBatchId = _incomingBatch.Id, ProductPartId = 55 }]
        }));

        _orderRepository.VerifyNoOtherCalls();
        _smtRepository.VerifyNoOtherCalls();
        _batchRepository.VerifyNoOtherCalls();
        _historyService.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(200)]
    [InlineData(999)]
    public async Task CreateAsync_RejectsProductWithoutOrdersInRequestedLot(int productId)
    {
        var otherLotOrder = CreateOrder(30, "LOT-OTHER", _incomingBatch);
        otherLotOrder.OrderLotProduct!.ProductId = 200;
        _orders.Add(otherLotOrder);

        var error = await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.CreateAsync(new SmtRegisterDto
        {
            LotNumber = "LOT-NEW", ProductId = productId,
            Items = [new() { PartBatchId = _incomingBatch.Id, ProductPartId = 55 }]
        }));

        Assert.Contains($"product {productId}", error.Message);
        Assert.Contains("LOT-NEW", error.Message);
        Assert.Empty(_histories);
        _smtRepository.Verify(repo => repo.AddAsync(It.IsAny<Smt>()), Times.Never);
        _orderRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_DoesNotUseOtherProductsRequirementsToValidateIncomingPart()
    {
        _incomingOrder.OrderParts.Clear();
        var otherProductOrder = CreateOrder(30, "LOT-NEW", _incomingBatch);
        otherProductOrder.OrderPoLot = _incomingOrder.OrderPoLot;
        otherProductOrder.OrderLotProduct!.ProductId = 200;
        _orders.Add(otherProductOrder);

        await Assert.ThrowsAsync<ArgumentException>(RegisterAsync);

        Assert.Empty(_histories);
        _smtRepository.Verify(repo => repo.AddAsync(It.IsAny<Smt>()), Times.Never);
        _orderRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_StillRejectsAmbiguousProductOwnershipOfPreviousStock()
    {
        var ambiguousSourceOrder = CreateOrder(30, "LOT-OLD", _previousSmt.PartBatch!);
        ambiguousSourceOrder.OrderPoLot = _previousOrder.OrderPoLot;
        ambiguousSourceOrder.OrderLotProduct!.ProductId = 200;
        _orders.Add(ambiguousSourceOrder);

        await Assert.ThrowsAsync<InvalidOperationException>(RegisterAsync);

        Assert.Empty(_histories);
        _smtRepository.Verify(repo => repo.AddAsync(It.IsAny<Smt>()), Times.Never);
        _orderRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Order>()), Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreateAsync_ResolvesPreviousStockOnlyFromItsAssignedOrders(bool otherProductHasDifferentBatch)
    {
        var unrelatedBatch = new PartBatch { Id = 99, PartId = _incomingBatch.PartId };
        var otherProductOrder = CreateOrder(30, "LOT-OLD", unrelatedBatch);
        otherProductOrder.OrderPoLot = _previousOrder.OrderPoLot;
        otherProductOrder.OrderLotProduct!.ProductId = 200;
        otherProductOrder.OrderLotProduct.Product.Id = 200;
        otherProductOrder.OrderLotProduct.Product.ProductParts.Single().LineId = 5;
        var otherRequirement = otherProductOrder.OrderParts.Single();
        otherRequirement.LineId = 5;
        if (!otherProductHasDifferentBatch)
            otherRequirement.OrderPartStks.Clear();
        _orders.Add(otherProductOrder);

        await RegisterAsync();

        Assert.Collection(_histories,
            history =>
            {
                Assert.Equal(_previousSmt.PartBatch!.StkNumber, history.StkNumber);
                Assert.Equal(PartBatchHistoryAction.Finish, history.Action);
            },
            history =>
            {
                Assert.Equal(_incomingBatch.StkNumber, history.StkNumber);
                Assert.Equal(PartBatchHistoryAction.Register, history.Action);
            });
        Assert.Equal(OrderStatus.Created, otherProductOrder.Status);
        Assert.Equal(otherProductHasDifferentBatch ? 1 : 0, otherRequirement.OrderPartStks.Count);
        _orderRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Order>()), Times.Once);
        _orderRepository.Verify(repo => repo.GetAllAsync(
            It.IsAny<Expression<Func<Order, bool>>>(),
            It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(),
            "OrderPoLot,OrderLotProduct.Product.ProductParts,OrderParts.OrderPartStks", false), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_DoesNotTreatAnotherProductsAssignedStockAsSelectedProductsStock()
    {
        _previousOrder.OrderLotProduct!.ProductId = 200;
        var unassignedMatchingOrder = CreateOrder(30, "LOT-OLD", _previousSmt.PartBatch!);
        unassignedMatchingOrder.OrderPoLot = _previousOrder.OrderPoLot;
        unassignedMatchingOrder.OrderParts.Single().OrderPartStks.Clear();
        _orders.Add(unassignedMatchingOrder);

        await RegisterAsync();

        var history = Assert.Single(_histories);
        Assert.Equal(_incomingBatch.StkNumber, history.StkNumber);
        Assert.Equal(PartBatchHistoryAction.Register, history.Action);
        Assert.Equal(OrderStatus.Created, _previousOrder.Status);
        Assert.Empty(unassignedMatchingOrder.OrderParts.Single().OrderPartStks);
    }

    [Fact]
    public async Task CreateAsync_StillRejectsAmbiguousLegacyStockWithoutAssignments()
    {
        _previousOrder.OrderParts.Single().OrderPartStks.Clear();
        var otherProductOrder = CreateOrder(30, "LOT-OLD", _previousSmt.PartBatch!);
        otherProductOrder.OrderPoLot = _previousOrder.OrderPoLot;
        otherProductOrder.OrderLotProduct!.ProductId = 200;
        otherProductOrder.OrderParts.Single().OrderPartStks.Clear();
        _orders.Add(otherProductOrder);

        await Assert.ThrowsAsync<InvalidOperationException>(RegisterAsync);

        Assert.Empty(_histories);
        _smtRepository.Verify(repo => repo.AddAsync(It.IsAny<Smt>()), Times.Never);
        _orderRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_RegistersUnassignedStkAndReplacesUnassignedPreviousStk()
    {
        Assert.Single(_incomingOrder.OrderParts).OrderPartStks.Clear();
        Assert.Single(_previousOrder.OrderParts).OrderPartStks.Clear();

        var result = Assert.Single(await RegisterAsync());

        Assert.Equal(_incomingOrder.OrderPoLot.OrderLotId, result.LotId);
        Assert.Equal(OrderStatus.SmtRegister, _incomingOrder.Status);
        Assert.Collection(_histories,
            history => Assert.Equal(PartBatchHistoryAction.Finish, history.Action),
            history => Assert.Equal(PartBatchHistoryAction.Register, history.Action));
    }

    [Fact]
    public async Task CreateAsync_PersistsNewAssignmentThroughOrderRepository()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new AppDbContext(options);
        var requirement = Assert.Single(_incomingOrder.OrderParts);
        requirement.OrderPartStks.Clear();
        requirement.PartCount = 250;
        requirement.Deficit = 75;
        _incomingOrder.Status = OrderStatus.Partial;
        _incomingOrder.OrderNumber = "ORDER-NEW";
        _incomingOrder.OrderType = "PRODUCT";
        _incomingOrder.OrderLotProduct!.Product!.Name = "Product 100";
        _incomingOrder.OrderLotProduct.Product.Code = "PRODUCT-100";
        context.Orders.Add(_incomingOrder);
        await context.SaveChangesAsync();
        var repository = new GenericRepository<Order>(context);
        _orderRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(),
                "OrderPoLot.OrderLot,OrderParts.OrderPartStks,OrderLotProduct.Product.ProductParts", true))
            .Returns((Expression<Func<Order, bool>> predicate,
                Func<IQueryable<Order>, IOrderedQueryable<Order>> orderBy, string includes, bool tracking) =>
                repository.GetAllAsync(predicate, orderBy, includes, tracking));
        _orderRepository.Setup(repo => repo.UpdateAsync(_incomingOrder))
            .Returns((Order order) => repository.UpdateAsync(order));

        await RegisterAsync();
        context.ChangeTracker.Clear();

        var assignment = Assert.Single(await context.OrderPartStks.ToListAsync());
        Assert.Equal(requirement.Id, assignment.OrderPartId);
        Assert.Equal(_incomingBatch.Id, assignment.PartBatchId);
        var savedRequirement = await context.Set<OrderParts>().SingleAsync();
        Assert.Equal(250, savedRequirement.PartCount);
        Assert.Equal(75, savedRequirement.Deficit);
        Assert.Equal(OrderStatus.Partial, (await context.Orders.SingleAsync()).Status);
    }

    [Fact]
    public async Task CreateAsync_StillRejectsPartMissingFromLotRequirements()
    {
        _incomingOrder.OrderParts.Clear();

        await Assert.ThrowsAsync<ArgumentException>(RegisterAsync);

        Assert.Empty(_histories);
        _smtRepository.Verify(repo => repo.AddAsync(It.IsAny<Smt>()), Times.Never);
    }

    [Theory]
    [InlineData(3, PartBatchHistoryAction.Register)]
    [InlineData(3, PartBatchHistoryAction.Finish)]
    [InlineData(4, PartBatchHistoryAction.Register)]
    [InlineData(5, PartBatchHistoryAction.Delivered)]
    public async Task CreateAsync_ReusesStkAcrossLotsWithoutRepeatingHistoricalSmtRegister(
        int latestAreaId, PartBatchHistoryAction latestAction)
    {
        _incomingBatch.PartHistories.Add(new PartHistory
        {
            Id = 1, AreaId = 3, Action = PartBatchHistoryAction.Register
        });
        _incomingBatch.PartHistories.Add(new PartHistory
        {
            Id = 2, AreaId = latestAreaId, Action = latestAction
        });
        _previousSmt.PartBatchId = _incomingBatch.Id;
        _previousSmt.PartBatch = _incomingBatch;
        Assert.Single(_incomingOrder.OrderParts).OrderPartStks.Clear();

        var result = Assert.Single(await RegisterAsync());

        Assert.Equal(_incomingOrder.OrderPoLot.OrderLotId, result.LotId);
        Assert.Equal(OrderStatus.SmtRegister, _incomingOrder.Status);
        Assert.Empty(_histories);
        _historyService.Verify(service => service.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()), Times.Never);
        _smtRepository.Verify(repo => repo.AddAsync(It.Is<Smt>(smt =>
            smt.LotId == _incomingOrder.OrderPoLot.OrderLotId && smt.PartBatchId == _incomingBatch.Id)), Times.Once);
    }

    [Theory]
    [InlineData(3, PartBatchHistoryAction.Acceptance)]
    [InlineData(3, PartBatchHistoryAction.Finish)]
    [InlineData(4, PartBatchHistoryAction.Register)]
    public async Task CreateAsync_CreatesSmtRegisterWhenOnlyOtherHistoriesExist(
        int areaId, PartBatchHistoryAction action)
    {
        _existingSmts.Clear();
        _incomingBatch.PartHistories.Add(new PartHistory { Id = 1, AreaId = areaId, Action = action });

        await RegisterAsync();

        var history = Assert.Single(_histories);
        Assert.Equal(_incomingBatch.StkNumber, history.StkNumber);
        Assert.Equal(3, history.AreaId);
        Assert.Equal(PartBatchHistoryAction.Register, history.Action);
    }

    [Fact]
    public async Task CreateAsync_FinishesReplacementEvenWhenIncomingStkAlreadyHasRegisterHistory()
    {
        _incomingBatch.PartHistories.Add(new PartHistory
        {
            Id = 1, AreaId = 3, Action = PartBatchHistoryAction.Register
        });

        await RegisterAsync();

        var history = Assert.Single(_histories);
        Assert.Equal("STK-OLD", history.StkNumber);
        Assert.Equal(PartBatchHistoryAction.Finish, history.Action);
    }

    [Fact]
    public async Task CreateAsync_MixedBatchesSkipOnlyPreviouslyRegisteredSmtHistory()
    {
        _existingSmts.Clear();
        _incomingBatch.PartHistories.Add(new PartHistory
        {
            Id = 1, AreaId = 3, Action = PartBatchHistoryAction.Register
        });
        Assert.Single(_incomingOrder.OrderParts).OrderPartStks.Clear();
        var newBatch = new PartBatch { Id = 3, PartId = 22, StkNumber = "STK-FIRST-REGISTER" };
        _incomingOrder.OrderParts.Add(new OrderParts { PartId = 22, LineId = 3, MachineId = 4 });
        _incomingOrder.OrderLotProduct!.Product.ProductParts.Add(
            new ProductPart { Id = 56, ProductId = 100, PartId = 22, JetNumber = 13, LineId = 3, MachineId = 4 });
        _batchRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                "PartHistories", It.IsAny<bool>()))
            .ReturnsAsync([_incomingBatch, newBatch]);

        var results = await _service.CreateAsync(new SmtRegisterDto
        {
            LotNumber = "LOT-NEW",
            ProductId = 100,
            Items = [new() { PartBatchId = _incomingBatch.Id, ProductPartId = 55 },
                new() { PartBatchId = newBatch.Id, ProductPartId = 56 }]
        });

        Assert.Equal(2, results.Count);
        var history = Assert.Single(_histories);
        Assert.Equal(newBatch.StkNumber, history.StkNumber);
        Assert.Equal(PartBatchHistoryAction.Register, history.Action);
        Assert.All(_incomingOrder.OrderParts, requirement =>
        {
            var expectedBatch = requirement.PartId == _incomingBatch.PartId ? _incomingBatch : newBatch;
            Assert.Equal(expectedBatch.Id, Assert.Single(requirement.OrderPartStks).PartBatchId);
        });
        _smtRepository.Verify(repo => repo.AddAsync(It.IsAny<Smt>()), Times.Exactly(2));
        _orderRepository.Verify(repo => repo.UpdateAsync(_incomingOrder), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_RejectsMultipleIncomingStksAtSamePosition()
    {
        var secondBatch = new PartBatch { Id = 3, PartId = 11, StkNumber = "STK-SECOND" };
        Assert.Single(_incomingOrder.OrderParts).OrderPartStks.Add(new OrderPartStk { PartBatchId = secondBatch.Id });
        _batchRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync([_incomingBatch, secondBatch]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CreateAsync(new SmtRegisterDto
        {
            LotNumber = "LOT-NEW",
            ProductId = 100,
            Items = [new() { PartBatchId = _incomingBatch.Id, ProductPartId = 55 },
                new() { PartBatchId = secondBatch.Id, ProductPartId = 55 }]
        }));

        Assert.Empty(_histories);
        _smtRepository.Verify(repo => repo.AddAsync(It.IsAny<Smt>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_RejectsMultipleActiveStksAtSamePosition()
    {
        var anotherBatch = new PartBatch
        {
            Id = 3,
            PartId = 11,
            StkNumber = "STK-OTHER",
            PartHistories = [new PartHistory { Id = 2, AreaId = 3, Action = PartBatchHistoryAction.Register }]
        };
        var anotherOrder = CreateOrder(30, "LOT-OTHER", anotherBatch);
        _orders.Add(anotherOrder);
        _existingSmts.Add(new Smt
        {
            Id = 2,
            PartBatchId = 3,
            PartBatch = anotherBatch,
            LotId = anotherOrder.OrderPoLot.OrderLotId,
            Lot = anotherOrder.OrderPoLot.OrderLot,
            UserId = 42,
            ProductSelect = string.Empty
        });

        await Assert.ThrowsAsync<InvalidOperationException>(RegisterAsync);

        Assert.Empty(_histories);
        _smtRepository.Verify(repo => repo.AddAsync(It.IsAny<Smt>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_UsesLatestSmtRecordForPreviouslySharedStk()
    {
        var latestOrder = CreateOrder(30, "LOT-LATEST", _previousSmt.PartBatch!);
        var requirement = Assert.Single(latestOrder.OrderParts);
        var bomPart = Assert.Single(latestOrder.OrderLotProduct!.Product.ProductParts);
        requirement.MachineId = bomPart.MachineId = 9;
        _orders.Add(latestOrder);
        _existingSmts.Add(new Smt
        {
            Id = 2,
            PartBatchId = _previousSmt.PartBatchId,
            PartBatch = _previousSmt.PartBatch,
            LotId = latestOrder.OrderPoLot.OrderLotId,
            Lot = latestOrder.OrderPoLot.OrderLot,
            UserId = 42,
            ProductSelect = string.Empty
        });

        await RegisterAsync();

        Assert.Equal(PartBatchHistoryAction.Register, Assert.Single(_histories).Action);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreateAsync_WhenAssignmentSaveFails_AbortsRegistrationTransaction(bool partial)
    {
        Transaction? transaction = null;
        if (partial)
            _incomingOrder.Status = OrderStatus.Partial;
        Assert.Single(_incomingOrder.OrderParts).OrderPartStks.Clear();
        _orderRepository.Setup(repo => repo.UpdateAsync(_incomingOrder))
            .Callback<Order>(order =>
            {
                Assert.Equal(_incomingBatch.Id, Assert.Single(Assert.Single(order.OrderParts).OrderPartStks).PartBatchId);
                transaction = Transaction.Current!.Clone();
            })
            .ThrowsAsync(new InvalidOperationException("Assignment save failed"));
        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(RegisterAsync);

            Assert.NotNull(transaction);
            Assert.Equal(TransactionStatus.Aborted, transaction.TransactionInformation.Status);
        }
        finally
        {
            transaction?.Dispose();
        }
    }

    [Fact]
    public async Task CreateAsync_WhenNewRegistrationFails_AbortsChangeoverTransaction()
    {
        Transaction? transaction = null;
        _historyService.Setup(service => service.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()))
            .Returns<PartHistoryCreateDto>(history =>
            {
                transaction ??= Transaction.Current!.Clone();
                if (history.Action == PartBatchHistoryAction.Register)
                    throw new InvalidOperationException("Registration failed");
                return Task.FromResult(new PartHistoryDto());
            });
        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(RegisterAsync);

            Assert.NotNull(transaction);
            Assert.Equal(TransactionStatus.Aborted, transaction.TransactionInformation.Status);
        }
        finally
        {
            transaction?.Dispose();
        }
    }
}
