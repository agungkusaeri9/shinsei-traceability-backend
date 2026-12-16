using System.Linq.Expressions;
using System.Text;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using DomainArea = ShinseiTraceabilitySystemApi.Domain.Entites.Area;
using DomainPrinterConfig = ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig;

namespace ShinseiTraceabilitySystemApi.Tests.Printer;

public class PrintLogAndReprintTests : IDisposable
{
    private readonly string _tempDir;
    private readonly PrintLogService _printLogService;

    public PrintLogAndReprintTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "shinsei-print-logs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _printLogService = new PrintLogService(baseDirectory: _tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    private sealed class TestablePrinterService : PrinterService
    {
        public Func<string, int, byte[], Task>? OnSend { get; set; }
        public List<(string Ip, int Port, byte[] Data)> SentPayloads { get; } = [];

        public TestablePrinterService(
            IPrintLogService printLogService,
            IPrinterConfigRepository? printerConfigRepository = null)
            : base(printLogService, printerConfigRepository)
        {
        }

        protected override async Task SendBytesAsync(
            string ip,
            int port,
            byte[] data,
            int timeoutSeconds,
            CancellationToken cancellationToken)
        {
            SentPayloads.Add((ip, port, data));
            if (OnSend != null)
                await OnSend(ip, port, data);
        }
    }

    [Fact]
    public async Task AppendAsync_WritesToDdMmYyyyFolder_AndDefaultsToTodayWithLimit10()
    {
        var today = DateTime.Now;
        var yesterday = today.AddDays(-1);

        for (int i = 1; i <= 12; i++)
        {
            await _printLogService.AppendAsync(new PrintLogEntry
            {
                Date = today.AddSeconds(i),
                Status = "Success",
                Type = "PartAcceptance",
                IP = "192.168.1.10",
                AreaId = 1,
                Location = "Warehouse",
                StkNumber = $"STK{i:D7}",
                Rak = $"RAK-{i}"
            });
        }

        await _printLogService.AppendAsync(new PrintLogEntry
        {
            Date = yesterday,
            Status = "Failed",
            Type = "SmtFinish",
            IP = "192.168.1.20",
            AreaId = 3,
            Location = "SMT",
            LotNumber = "LOT-OLD",
            ErrorMessage = "Timed out"
        });

        var expectedFile = Path.Combine(_tempDir, "logs-print", $"{today:yyyy-MM-dd}.jsonl");
        Assert.True(File.Exists(expectedFile));

        var page1 = await _printLogService.GetLogsAsync(new PrintLogFilter());
        Assert.Equal(1, page1.Page);
        Assert.Equal(10, page1.Limit);
        Assert.Equal(12, page1.Total);
        Assert.Equal(2, page1.TotalPages);
        Assert.Equal(10, page1.Items.Count);
        Assert.True(page1.HasNextPage);
        Assert.False(page1.HasPreviousPage);
        Assert.Equal("STK0000012", page1.Items[0].StkNumber);

        var page2 = await _printLogService.GetLogsAsync(new PrintLogFilter { Page = 2 });
        Assert.Equal(2, page2.Items.Count);
        Assert.False(page2.HasNextPage);
        Assert.True(page2.HasPreviousPage);
        Assert.Equal("STK0000001", page2.Items[1].StkNumber);

        var yesterdayResult = await _printLogService.GetLogsAsync(new PrintLogFilter
        {
            Date = DateOnly.FromDateTime(yesterday)
        });
        var item = Assert.Single(yesterdayResult.Items);
        Assert.Equal("LOT-OLD", item.LotNumber);
        Assert.Equal("Failed", item.Status);
    }

    [Fact]
    public async Task GetLogsAsync_FiltersByLocationAndTypeAndStatus()
    {
        var today = DateTime.Now;
        await _printLogService.AppendAsync(new PrintLogEntry
        {
            Date = today,
            Status = "Success",
            Type = "PartAcceptance",
            IP = "192.168.1.10",
            AreaId = 1,
            Location = "Warehouse",
            StkNumber = "STK0000001",
            Rak = "RAK-A1"
        });
        await _printLogService.AppendAsync(new PrintLogEntry
        {
            Date = today.AddSeconds(1),
            Status = "Failed",
            Type = "SmtFinish",
            IP = "192.168.1.20",
            AreaId = 3,
            Location = "SMT",
            LotNumber = "LOT-99",
            ErrorMessage = "Connection refused"
        });

        var byLocation = await _printLogService.GetLogsAsync(new PrintLogFilter { Location = "SMT" });
        Assert.Single(byLocation.Items);
        Assert.Equal("LOT-99", byLocation.Items[0].LotNumber);

        var byRakLocation = await _printLogService.GetLogsAsync(new PrintLogFilter { Location = "RAK-A1" });
        Assert.Single(byRakLocation.Items);
        Assert.Equal("STK0000001", byRakLocation.Items[0].StkNumber);

        var byType = await _printLogService.GetLogsAsync(new PrintLogFilter { Type = "PartAcceptance" });
        Assert.Single(byType.Items);
        Assert.Equal("PartAcceptance", byType.Items[0].Type);
    }

    [Fact]
    public async Task PrintPartAcceptanceAsync_LogsSuccessAndFailureWithResolvedLocation()
    {
        var configRepo = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        configRepo.Setup(r => r.GetByAsync(
                It.IsAny<Expression<Func<DomainPrinterConfig, bool>>>(),
                "Area"))
            .ReturnsAsync(new DomainPrinterConfig
            {
                Id = 1,
                AreaId = 2,
                IP = "192.168.10.5",
                Area = new DomainArea { Id = 2, Name = "Warehouse" }
            });

        var printerService = new TestablePrinterService(_printLogService, configRepo.Object);

        await printerService.PrintPartAcceptanceAsync(new PrintPartAcceptance
        {
            IP = "192.168.10.5",
            AreaId = 2,
            STK = "STK0000101",
            PartNo = "PART-01",
            Qty = "500",
            Pddm = "PDDM001",
            Rak = "RAK-B2"
        });

        printerService.OnSend = (_, _, _) => throw new TimeoutException("Printer timeout");

        await Assert.ThrowsAsync<TimeoutException>(() => printerService.PrintPartAcceptanceAsync(new PrintPartAcceptance
        {
            IP = "192.168.10.5",
            AreaId = 2,
            STK = "STK0000102",
            PartNo = "PART-02",
            Qty = "250",
            Pddm = "PDDM002",
            Rak = "RAK-B3"
        }));

        var logs = await _printLogService.GetLogsAsync(new PrintLogFilter());
        Assert.Equal(2, logs.Total);

        var failed = logs.Items[0];
        Assert.Equal("Failed", failed.Status);
        Assert.Equal("Printer timeout", failed.ErrorMessage);
        Assert.Equal("Warehouse", failed.Location);
        Assert.Equal("STK0000102", failed.StkNumber);
        Assert.Equal("PartAcceptance", failed.Type);

        var success = logs.Items[1];
        Assert.Equal("Success", success.Status);
        Assert.Equal("Warehouse", success.Location);
        Assert.Equal("STK0000101", success.StkNumber);
    }

    [Fact]
    public async Task ReprintAsync_WhenReprintFailsAgainThenSucceeds_UpdatesExistingRowWithoutAddingDuplicateRows()
    {
        var yesterday = DateTime.Now.AddDays(-1);
        var yesterdayDate = DateOnly.FromDateTime(yesterday);
        var originalId = "origfailed001";

        await _printLogService.AppendAsync(new PrintLogEntry
        {
            Id = originalId,
            Date = yesterday,
            Status = "Failed",
            Type = "PartAcceptance",
            IP = "192.168.10.5",
            Port = 9100,
            AreaId = 2,
            Location = "Warehouse",
            StkNumber = "STK0000777",
            PartNo = "PART-777",
            Qty = "100",
            Pddm = "PDDM-777",
            Rak = "RAK-C1",
            ErrorMessage = "Offline",
            TryCount = 1
        });

        var printerService = new TestablePrinterService(_printLogService)
        {
            OnSend = (_, _, _) => throw new TimeoutException("Still offline")
        };

        await Assert.ThrowsAsync<TimeoutException>(() => printerService.ReprintAsync(originalId));

        var afterSecondFail = await _printLogService.GetLogsAsync(new PrintLogFilter { Date = yesterdayDate });
        Assert.Equal(1, afterSecondFail.Total);
        var failedRow = Assert.Single(afterSecondFail.Items);
        Assert.Equal(originalId, failedRow.Id);
        Assert.Equal("Failed", failedRow.Status);
        Assert.Equal("Still offline", failedRow.ErrorMessage);
        Assert.Equal(2, failedRow.TryCount);
        Assert.True(failedRow.IsReprint);
        Assert.NotNull(failedRow.LastTryAt);

        var todayLogsAfterFail = await _printLogService.GetLogsAsync(new PrintLogFilter());
        Assert.Empty(todayLogsAfterFail.Items);

        printerService.OnSend = null;
        var reprinted = await printerService.ReprintAsync(originalId);

        Assert.Equal(originalId, reprinted.Id);
        Assert.Equal("Success", reprinted.Status);
        Assert.Null(reprinted.ErrorMessage);
        Assert.True(reprinted.IsReprint);
        Assert.Equal(3, reprinted.TryCount);
        Assert.Equal("192.168.10.5", reprinted.IP);
        Assert.Equal("STK0000777", reprinted.StkNumber);
        Assert.Equal("Warehouse", reprinted.Location);

        var sentPayload = printerService.SentPayloads[^1];
        Assert.Equal("192.168.10.5", sentPayload.Ip);
        var tpcl = Encoding.ASCII.GetString(sentPayload.Data);
        Assert.Contains("STK0000777", tpcl);
        Assert.Contains("PART-777", tpcl);
        Assert.Contains("RAK-C1", tpcl);

        var afterSuccess = await _printLogService.GetLogsAsync(new PrintLogFilter { Date = yesterdayDate });
        Assert.Equal(1, afterSuccess.Total);
        var updatedRow = Assert.Single(afterSuccess.Items);
        Assert.Equal(originalId, updatedRow.Id);
        Assert.Equal("Success", updatedRow.Status);
        Assert.Null(updatedRow.ErrorMessage);
        Assert.Equal(3, updatedRow.TryCount);
        Assert.True(updatedRow.IsReprint);
    }

    [Fact]
    public async Task ReprintAsync_ForSmtFinish_ReprintsLotLabelAndIncrementsTryCount()
    {
        var originalId = "smtorig001";
        await _printLogService.AppendAsync(new PrintLogEntry
        {
            Id = originalId,
            Date = DateTime.Now,
            Status = "Success",
            Type = "SmtFinish",
            IP = "192.168.20.5",
            Port = 9100,
            AreaId = 3,
            Location = "SMT",
            LotNumber = "LOT-2026-01",
            Model = "MDL-X",
            Customer = "CUST-A"
        });

        var printerService = new TestablePrinterService(_printLogService);
        var reprinted = await printerService.ReprintAsync(originalId);

        Assert.Equal(originalId, reprinted.Id);
        Assert.Equal("Success", reprinted.Status);
        Assert.Equal("SmtFinish", reprinted.Type);
        Assert.Equal("LOT-2026-01", reprinted.LotNumber);
        Assert.True(reprinted.IsReprint);
        Assert.Equal(2, reprinted.TryCount);

        var todayLogs = await _printLogService.GetLogsAsync(new PrintLogFilter());
        Assert.Equal(1, todayLogs.Total);
        Assert.Equal(2, todayLogs.Items[0].TryCount);

        var sentPayload = Assert.Single(printerService.SentPayloads);
        var tpcl = Encoding.ASCII.GetString(sentPayload.Data);
        Assert.Contains("LOT-2026-01", tpcl);
        Assert.Contains("MDL-X", tpcl);
        Assert.Contains("CUST-A", tpcl);
    }

    [Fact]
    public async Task ReprintAsync_WhenIdNotFound_ThrowsKeyNotFoundException()
    {
        var printerService = new TestablePrinterService(_printLogService);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => printerService.ReprintAsync("missing-id"));
    }
}
