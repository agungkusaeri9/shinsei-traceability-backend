using System.Linq.Expressions;
using System.Transactions;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Extentions;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using DomainBox = ShinseiTraceabilitySystemApi.Domain.Entites.Box;

namespace ShinseiTraceabilitySystemApi.Tests.AssyTests;

public class AssyChangeoverTests
{
    private readonly Mock<IGenericRepository<Assy>> _assyRepository = new(MockBehavior.Strict);
    private readonly Mock<IGenericRepository<AssyBox>> _assyBoxRepository = new(MockBehavior.Strict);
    private readonly Mock<IGenericRepository<OrderLot>> _lotRepository = new(MockBehavior.Strict);
    private readonly Mock<IGenericRepository<DomainBox>> _boxRepository = new(MockBehavior.Strict);
    private readonly Mock<IPartBatchRepository> _batchRepository = new(MockBehavior.Strict);
    private readonly Mock<ISmtRepository> _smtRepository = new(MockBehavior.Strict);
    private readonly Mock<IPartHistoryService> _historyService = new(MockBehavior.Strict);
    private readonly List<Assy> _assys = [];
    private readonly List<AssyBox> _assyBoxes = [];
    private readonly List<Smt> _smts = [];
    private readonly List<PartBatch> _batches = [];
    private readonly List<PartHistoryCreateDto> _histories = [];
    private readonly OrderLot _lot = new() { Id = 2, LotNumber = "LOT-NEW" };
    private readonly DomainBox _box = new() { Id = 10, Name = "BOX-NEW" };
    private readonly PartBatch _incoming;
    private readonly PartBatch _previous;
    private readonly AssyService _service;
    private int _nextHistoryId = 100;

    public AssyChangeoverTests()
    {
        _incoming = CreateBatch(2, 11, 4, PartBatchHistoryAction.Acceptance);
        _previous = CreateBatch(1, 11, 4, PartBatchHistoryAction.Register);
        _batches.AddRange([_incoming, _previous]);
        AddAssy(_previous, 1);

        _lotRepository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Expression<Func<OrderLot, bool>> predicate, string includes) =>
                predicate.Compile()(_lot) ? _lot : null);
        _smtRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<Smt, bool>>>(),
                It.IsAny<Func<IQueryable<Smt>, IOrderedQueryable<Smt>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<Smt, bool>> predicate,
                Func<IQueryable<Smt>, IOrderedQueryable<Smt>> orderBy, string includes, bool tracking) =>
                _smts.Where(predicate.Compile()).ToList());
        _batchRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<PartBatch, bool>> predicate,
                Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>> orderBy, string includes, bool tracking) =>
                _batches.Where(predicate.Compile()).ToList());
        _assyRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<Assy, bool>>>(),
                It.IsAny<Func<IQueryable<Assy>, IOrderedQueryable<Assy>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<Assy, bool>> predicate,
                Func<IQueryable<Assy>, IOrderedQueryable<Assy>> orderBy, string includes, bool tracking) =>
                _assys.Where(predicate.Compile()).ToList());
        _assyRepository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<Assy, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Expression<Func<Assy, bool>> predicate, string includes) =>
                _assys.FirstOrDefault(predicate.Compile()));
        _assyRepository.Setup(repo => repo.AddAsync(It.IsAny<Assy>()))
            .ReturnsAsync((Assy assy) =>
            {
                assy.Id = _assys.Count + 1;
                assy.OrderLot = _lot;
                assy.PartBatch = assy.PartBatchId.HasValue
                    ? _batches.Single(batch => batch.Id == assy.PartBatchId.Value)
                    : null;
                _assys.Add(assy);
                return assy;
            });
        _historyService.Setup(service => service.GetLatestByStkNumberAsync(It.IsAny<string>()))
            .Returns<string>(stk =>
            {
                var batch = _batches.Single(batch => batch.StkNumber == stk);
                var latest = batch.PartHistories.MaxBy(history => history.Id);
                if (latest == null)
                    throw new KeyNotFoundException("No history");
                return Task.FromResult(new PartHistoryDto
                {
                    PartBatchId = batch.Id, AreaId = latest.AreaId, Action = latest.Action.ToString()
                });
            });
        _historyService.Setup(service => service.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()))
            .Returns<PartHistoryCreateDto>(history =>
            {
                _histories.Add(history);
                _batches.Single(batch => batch.StkNumber == history.StkNumber).PartHistories.Add(new PartHistory
                {
                    Id = ++_nextHistoryId, AreaId = history.AreaId, Action = history.Action
                });
                return Task.FromResult(new PartHistoryDto());
            });
        _boxRepository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<DomainBox, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Expression<Func<DomainBox, bool>> predicate, string includes) =>
                predicate.Compile()(_box) ? _box : null);
        _boxRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<DomainBox, bool>>>(),
                It.IsAny<Func<IQueryable<DomainBox>, IOrderedQueryable<DomainBox>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<DomainBox, bool>> predicate,
                Func<IQueryable<DomainBox>, IOrderedQueryable<DomainBox>> orderBy, string includes, bool tracking) =>
                new[] { _box }.Where(predicate.Compile()).ToList());
        _boxRepository.Setup(repo => repo.UpdateAsync(_box)).ReturnsAsync(_box);
        _assyBoxRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<AssyBox, bool>>>(),
                It.IsAny<Func<IQueryable<AssyBox>, IOrderedQueryable<AssyBox>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<AssyBox, bool>> predicate,
                Func<IQueryable<AssyBox>, IOrderedQueryable<AssyBox>> orderBy, string includes, bool tracking) =>
                _assyBoxes.Where(predicate.Compile()).ToList());
        _assyBoxRepository.Setup(repo => repo.AddAsync(It.IsAny<AssyBox>()))
            .ReturnsAsync((AssyBox box) =>
            {
                box.Id = _assyBoxes.Count + 1;
                _assyBoxes.Add(box);
                return box;
            });
        _assyBoxRepository.Setup(repo => repo.UpdateAsync(It.IsAny<AssyBox>()))
            .ReturnsAsync((AssyBox box) => box);

        _service = new AssyService(
            _assyRepository.Object, _assyBoxRepository.Object, _lotRepository.Object,
            _boxRepository.Object, _batchRepository.Object, _smtRepository.Object,
            Mock.Of<ICurrentUserService>(user => user.UserId == 42), _historyService.Object);
    }

    private static PartBatch CreateBatch(int id, int partId, int areaId, PartBatchHistoryAction action)
    {
        return new PartBatch
        {
            Id = id, PartId = partId, StkNumber = $"STK-{id}",
            PartHistories = [new PartHistory { Id = 1, AreaId = areaId, Action = action }]
        };
    }

    private void AddAssy(PartBatch batch, int lotId)
    {
        _assys.Add(new Assy
        {
            Id = _assys.Count + 1, LotId = lotId,
            PartBatchId = batch.Id, PartBatch = batch, UserId = 42
        });
    }

    private void AddSmt(PartBatch batch)
    {
        _smts.Add(new Smt
        {
            Id = _smts.Count + 1, LotId = _lot.Id, Lot = _lot,
            PartBatchId = batch.Id, PartBatch = batch, UserId = 42, ProductSelect = string.Empty
        });
    }

    private Task<AssyDto> RegisterAsync(params PartBatch[] batches) => _service.CreateAsync(new AssyCreateDto
    {
        LotNumber = _lot.LotNumber, Stks = batches.Select(batch => batch.StkNumber).ToList()
    });

    [Theory]
    [InlineData(3, PartBatchHistoryAction.Finish, true)]
    [InlineData(3, PartBatchHistoryAction.Register, false)]
    [InlineData(3, PartBatchHistoryAction.Acceptance, false)]
    [InlineData(4, PartBatchHistoryAction.Acceptance, false)]
    [InlineData(4, PartBatchHistoryAction.Register, false)]
    [InlineData(4, PartBatchHistoryAction.Finish, false)]
    [InlineData(5, PartBatchHistoryAction.Delivered, false)]
    [InlineData(0, PartBatchHistoryAction.Finish, false)]
    public async Task RegisterAsync_SmtSourceRequiresLatestHistoryToBeSmtFinish(
        int areaId, PartBatchHistoryAction action, bool shouldRegister)
    {
        var batch = CreateBatch(3, 22, 3, PartBatchHistoryAction.Finish);
        if (areaId == 0)
            batch.PartHistories.Clear();
        else
            batch.PartHistories.Add(new PartHistory { Id = 2, AreaId = areaId, Action = action });
        _batches.Add(batch);
        AddSmt(batch);
        AddSmt(batch);

        var result = await RegisterAsync();

        Assert.Empty(result.Parts);
        Assert.Equal(shouldRegister ? 1 : 0, _histories.Count);
        Assert.All(_histories, history =>
        {
            Assert.Equal(batch.StkNumber, history.StkNumber);
            Assert.Equal(4, history.AreaId);
            Assert.Equal(PartBatchHistoryAction.Register, history.Action);
        });
        _historyService.Verify(service => service.GetLatestByStkNumberAsync(It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task RegisterAsync_DtoReplacementFinishesSamePartWithinOrAcrossLots(int previousLotId)
    {
        _assys[0].LotId = previousLotId;

        var result = await RegisterAsync(_incoming);

        Assert.Equal(_incoming.Id, Assert.Single(result.Parts).PartBatchId);
        Assert.Collection(_histories,
            history =>
            {
                Assert.Equal(_previous.StkNumber, history.StkNumber);
                Assert.Equal(4, history.AreaId);
                Assert.Equal(PartBatchHistoryAction.Finish, history.Action);
                Assert.Contains(_incoming.StkNumber, history.Remark);
            },
            history =>
            {
                Assert.Equal(_incoming.StkNumber, history.StkNumber);
                Assert.Equal(4, history.AreaId);
                Assert.Equal(PartBatchHistoryAction.Register, history.Action);
            });
    }

    [Theory]
    [InlineData(4, PartBatchHistoryAction.Finish)]
    [InlineData(4, PartBatchHistoryAction.Acceptance)]
    [InlineData(3, PartBatchHistoryAction.Register)]
    [InlineData(5, PartBatchHistoryAction.Delivered)]
    public async Task RegisterAsync_DoesNotFinishInactiveOrDownstreamDtoBatch(
        int areaId, PartBatchHistoryAction action)
    {
        _previous.PartHistories.Add(new PartHistory { Id = 2, AreaId = areaId, Action = action });

        await RegisterAsync(_incoming);

        Assert.Equal(_incoming.StkNumber, Assert.Single(_histories).StkNumber);
        Assert.Equal(PartBatchHistoryAction.Register, _histories[0].Action);
    }

    [Fact]
    public async Task RegisterAsync_DoesNotFinishOtherPartsOrBatchesWithoutDtoRecords()
    {
        _previous.PartId = 99;
        var smtOnly = CreateBatch(3, _incoming.PartId, 4, PartBatchHistoryAction.Register);
        _batches.Add(smtOnly);
        AddSmt(smtOnly);

        await RegisterAsync(_incoming);

        Assert.Equal(_incoming.StkNumber, Assert.Single(_histories).StkNumber);
        Assert.Equal(PartBatchHistoryAction.Register, _histories[0].Action);
    }

    [Fact]
    public async Task RegisterAsync_FinishesEachPriorActiveDtoBatchOnce()
    {
        var other = CreateBatch(3, _incoming.PartId, 4, PartBatchHistoryAction.Register);
        _batches.Add(other);
        AddAssy(other, 3);
        AddAssy(_previous, 4);

        await RegisterAsync(_incoming);

        Assert.Equal(3, _histories.Count);
        Assert.Equal(2, _histories.Count(history => history.Action == PartBatchHistoryAction.Finish));
        Assert.Single(_histories, history => history.StkNumber == _previous.StkNumber);
        Assert.Single(_histories, history => history.StkNumber == other.StkNumber);
        Assert.Equal(PartBatchHistoryAction.Register, _histories.Last().Action);
    }

    [Fact]
    public async Task RegisterAsync_HandlesDifferentIncomingPartsIndependently()
    {
        var incomingOtherPart = CreateBatch(3, 22, 4, PartBatchHistoryAction.Acceptance);
        var previousOtherPart = CreateBatch(4, 22, 4, PartBatchHistoryAction.Register);
        var unrelated = CreateBatch(5, 99, 4, PartBatchHistoryAction.Register);
        _batches.AddRange([incomingOtherPart, previousOtherPart, unrelated]);
        AddAssy(previousOtherPart, 3);
        AddAssy(unrelated, 4);

        await RegisterAsync(_incoming, incomingOtherPart);

        Assert.Equal(4, _histories.Count);
        var firstFinish = Assert.Single(_histories, history => history.StkNumber == _previous.StkNumber);
        Assert.Equal(PartBatchHistoryAction.Finish, firstFinish.Action);
        Assert.Contains(_incoming.StkNumber, firstFinish.Remark);
        var otherFinish = Assert.Single(_histories, history => history.StkNumber == previousOtherPart.StkNumber);
        Assert.Equal(PartBatchHistoryAction.Finish, otherFinish.Action);
        Assert.Contains(incomingOtherPart.StkNumber, otherFinish.Remark);
        Assert.Equal(2, _histories.Count(history => history.Action == PartBatchHistoryAction.Register));
        Assert.DoesNotContain(_histories, history => history.StkNumber == unrelated.StkNumber);
    }

    [Fact]
    public async Task RegisterAsync_DoesNotFinishIncomingStkPreviouslyAssignedToAnotherLot()
    {
        _assys.Clear();
        AddAssy(_incoming, 1);

        await RegisterAsync(_incoming);

        var history = Assert.Single(_histories);
        Assert.Equal(_incoming.StkNumber, history.StkNumber);
        Assert.Equal(PartBatchHistoryAction.Register, history.Action);
    }

    [Fact]
    public async Task RegisterAsync_RejectsTwoIncomingDtoStksForSamePartBeforeWriting()
    {
        var other = CreateBatch(3, _incoming.PartId, 4, PartBatchHistoryAction.Acceptance);
        _batches.Add(other);

        await Assert.ThrowsAsync<InvalidOperationException>(() => RegisterAsync(_incoming, other));

        Assert.Empty(_histories);
        _assyRepository.Verify(repo => repo.AddAsync(It.IsAny<Assy>()), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_RejectsUnacceptedDtoWithoutFinishingPreviousBatch()
    {
        _incoming.PartHistories.Add(new PartHistory { Id = 2, AreaId = 3, Action = PartBatchHistoryAction.Acceptance });

        await Assert.ThrowsAsync<InvalidOperationException>(() => RegisterAsync(_incoming));

        Assert.Empty(_histories);
        _assyRepository.Verify(repo => repo.AddAsync(It.IsAny<Assy>()), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_KeepsSameLotDuplicateValidation()
    {
        AddAssy(_incoming, _lot.Id);

        await Assert.ThrowsAsync<ConflictException>(() => RegisterAsync(_incoming));

        Assert.Empty(_histories);
        _assyRepository.Verify(repo => repo.AddAsync(It.IsAny<Assy>()), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_DtoAlsoInSmtGetsOneRegisterHistory()
    {
        AddSmt(_incoming);

        await RegisterAsync(_incoming);

        Assert.Single(_histories, history =>
            history.StkNumber == _incoming.StkNumber && history.Action == PartBatchHistoryAction.Register);
    }

    [Theory]
    [InlineData(PartBatchHistoryAction.Finish)]
    [InlineData(PartBatchHistoryAction.Register)]
    public async Task RegisterAsync_WhenHistoryWriteFails_AbortsReplacementTransaction(
        PartBatchHistoryAction failedAction)
    {
        Transaction? transaction = null;
        _historyService.Setup(service => service.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()))
            .Returns<PartHistoryCreateDto>(history =>
            {
                transaction ??= Transaction.Current!.Clone();
                if (history.Action == failedAction)
                    throw new InvalidOperationException("History write failed");
                return Task.FromResult(new PartHistoryDto());
            });
        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => RegisterAsync(_incoming));

            Assert.NotNull(transaction);
            Assert.Equal(TransactionStatus.Aborted, transaction.TransactionInformation.Status);
            _assyRepository.Verify(repo => repo.AddAsync(It.IsAny<Assy>()),
                failedAction == PartBatchHistoryAction.Finish ? Times.Never() : Times.Once());
            _historyService.Verify(service => service.CreatePartHistory(
                It.Is<PartHistoryCreateDto>(history => history.Action == PartBatchHistoryAction.Finish)), Times.Once);
        }
        finally
        {
            transaction?.Dispose();
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FinishAsync_OnlySmtSourceFinishesEvenWhenDtoBatchAlsoHasSmtRecord(bool dtoAlsoInSmt)
    {
        _incoming.PartHistories.Single().Action = PartBatchHistoryAction.Register;
        AddAssy(_incoming, _lot.Id);
        if (dtoAlsoInSmt)
            AddSmt(_incoming);
        var smtBatch = CreateBatch(3, 22, 4, PartBatchHistoryAction.Register);
        _batches.Add(smtBatch);
        AddSmt(smtBatch);

        await _service.FinishAsync(new AssyBoxCreateDto { LotNumber = _lot.LotNumber, BoxName = _box.Name });

        var history = Assert.Single(_histories);
        Assert.Equal(smtBatch.StkNumber, history.StkNumber);
        Assert.Equal(4, history.AreaId);
        Assert.Equal(PartBatchHistoryAction.Finish, history.Action);
        Assert.Equal(PartBatchHistoryAction.Register, _incoming.PartHistories.MaxBy(item => item.Id)!.Action);
        Assert.True(_box.Used);
    }

    [Theory]
    [InlineData(4, PartBatchHistoryAction.Register, true)]
    [InlineData(4, PartBatchHistoryAction.Finish, false)]
    [InlineData(4, PartBatchHistoryAction.Acceptance, false)]
    [InlineData(3, PartBatchHistoryAction.Register, false)]
    [InlineData(3, PartBatchHistoryAction.Finish, false)]
    [InlineData(5, PartBatchHistoryAction.Register, false)]
    [InlineData(5, PartBatchHistoryAction.Delivered, false)]
    [InlineData(0, PartBatchHistoryAction.Register, false)]
    public async Task FinishAsync_SmtSourceRequiresLatestHistoryToBeAssemblyRegister(
        int areaId, PartBatchHistoryAction action, bool shouldFinish)
    {
        var batch = CreateBatch(3, 22, 4, PartBatchHistoryAction.Register);
        if (areaId == 0)
        {
            batch.PartHistories.Clear();
        }
        else
        {
            batch.PartHistories.Single().CreatedAt = new DateTime(2026, 11, 20);
            batch.PartHistories.Add(new PartHistory
            {
                Id = 2, AreaId = areaId, Action = action, CreatedAt = new DateTime(2026, 11, 19)
            });
        }
        _batches.Add(batch);
        AddSmt(batch);

        await _service.FinishAsync(new AssyBoxCreateDto { LotNumber = _lot.LotNumber, BoxName = _box.Name });

        Assert.Equal(shouldFinish ? 1 : 0, _histories.Count);
        Assert.All(_histories, history =>
        {
            Assert.Equal(batch.StkNumber, history.StkNumber);
            Assert.Equal(4, history.AreaId);
            Assert.Equal(PartBatchHistoryAction.Finish, history.Action);
        });
        Assert.True(_box.Used);
    }

    [Theory]
    [InlineData(4, PartBatchHistoryAction.Register, true)]
    [InlineData(4, PartBatchHistoryAction.Finish, true)]
    [InlineData(4, PartBatchHistoryAction.Acceptance, false)]
    [InlineData(3, PartBatchHistoryAction.Register, false)]
    [InlineData(3, PartBatchHistoryAction.Finish, false)]
    [InlineData(5, PartBatchHistoryAction.Register, false)]
    [InlineData(5, PartBatchHistoryAction.Finish, false)]
    [InlineData(5, PartBatchHistoryAction.Delivered, false)]
    [InlineData(4, PartBatchHistoryAction.Delivered, false)]
    [InlineData(0, PartBatchHistoryAction.Register, false)]
    public async Task CreateDeliveredAsync_RequiresLatestAssemblyRegisterOrFinishForBothSources(
        int areaId, PartBatchHistoryAction action, bool shouldDeliver)
    {
        _box.Used = true;
        _assyBoxes.Add(new AssyBox { Id = 1, LotId = _lot.Id, BoxId = _box.Id, UserId = 42 });
        var smtBatch = CreateBatch(3, 22, 4, PartBatchHistoryAction.Register);
        var dtoBatch = CreateBatch(4, 33, 4, PartBatchHistoryAction.Register);
        var sharedBatch = CreateBatch(5, 44, 4, PartBatchHistoryAction.Register);
        var batches = new[] { smtBatch, dtoBatch, sharedBatch };
        foreach (var batch in batches)
        {
            if (areaId == 0)
            {
                batch.PartHistories.Clear();
            }
            else
            {
                batch.PartHistories.Single().CreatedAt = new DateTime(2026, 11, 20);
                batch.PartHistories.Add(new PartHistory
                {
                    Id = 2, AreaId = areaId, Action = action, CreatedAt = new DateTime(2026, 11, 19)
                });
            }
            _batches.Add(batch);
        }
        AddSmt(smtBatch);
        AddAssy(dtoBatch, _lot.Id);
        AddSmt(sharedBatch);
        AddAssy(sharedBatch, _lot.Id);

        var result = await _service.CreateDeliveredAsync(new AssyBoxDelivered { BoxNames = [_box.Name] });

        Assert.Equal(shouldDeliver ? 3 : 0, _histories.Count);
        Assert.All(_histories, history =>
        {
            Assert.Equal(5, history.AreaId);
            Assert.Equal(PartBatchHistoryAction.Delivered, history.Action);
        });
        if (shouldDeliver)
        {
            Assert.All(batches, batch =>
                Assert.Single(_histories, history => history.StkNumber == batch.StkNumber));
        }
        Assert.False(_box.Used);
        Assert.NotNull(_assyBoxes[0].DeliveredAt);
        Assert.NotNull(result.DeliveredAt);
        Assert.Equal(_lot.LotNumber, result.LotNumber);
    }

    [Fact]
    public async Task CreateDeliveredAsync_StillDeliversBothSourcesAndDeduplicatesOverlap()
    {
        _box.Used = true;
        _assyBoxes.Add(new AssyBox { Id = 1, LotId = _lot.Id, BoxId = _box.Id, UserId = 42 });
        _incoming.PartHistories.Single().Action = PartBatchHistoryAction.Register;
        AddAssy(_incoming, _lot.Id);
        AddSmt(_incoming);
        var smtBatch = CreateBatch(3, 22, 4, PartBatchHistoryAction.Finish);
        _batches.Add(smtBatch);
        AddSmt(smtBatch);
        var delivered = CreateBatch(4, 33, 5, PartBatchHistoryAction.Delivered);
        _batches.Add(delivered);
        AddSmt(delivered);
        AddAssy(delivered, _lot.Id);

        await _service.CreateDeliveredAsync(new AssyBoxDelivered { BoxNames = [_box.Name] });

        Assert.Equal(2, _histories.Count);
        Assert.All(_histories, history =>
        {
            Assert.Equal(5, history.AreaId);
            Assert.Equal(PartBatchHistoryAction.Delivered, history.Action);
        });
        Assert.Contains(_histories, history => history.StkNumber == _incoming.StkNumber);
        Assert.Contains(_histories, history => history.StkNumber == smtBatch.StkNumber);
        Assert.False(_box.Used);
        Assert.NotNull(_assyBoxes[0].DeliveredAt);
    }
}
