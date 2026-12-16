using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class PrinterService : IPrinterService
    {
        private const int DefaultPrinterPort = 9100;

        private readonly IPrintLogService? _printLogService;
        private readonly IPrinterConfigRepository? _printerConfigRepository;
        private readonly ILogger<PrinterService>? _logger;

        public PrinterService(
            IPrintLogService? printLogService = null,
            IPrinterConfigRepository? printerConfigRepository = null,
            ILogger<PrinterService>? logger = null)
        {
            _printLogService = printLogService;
            _printerConfigRepository = printerConfigRepository;
            _logger = logger;
        }

        public async Task PrintAsync(string ip, int port, string content, CancellationToken cancellationToken = default)
        {
            var (resolvedAreaId, resolvedLocation) = await ResolveLocationAsync(null, null, ip);
            var now = DateTime.Now;
            var entry = new PrintLogEntry
            {
                Id = Guid.NewGuid().ToString("N"),
                Date = now,
                Type = "Custom",
                IP = ip,
                Port = port,
                AreaId = resolvedAreaId,
                Location = resolvedLocation,
                Content = content,
                TryCount = 1,
                LastTryAt = now
            };

            byte[] data = Encoding.ASCII.GetBytes(content);
            await SendAndLogAsync(entry, data, timeoutSeconds: 15, cancellationToken);
        }

        public async Task PrintPartAcceptanceAsync(PrintPartAcceptance dto, CancellationToken cancellationToken = default)
        {
            string tpcl = BuildPartAcceptanceTpcl(dto);
            var (resolvedAreaId, resolvedLocation) = await ResolveLocationAsync(dto.AreaId, dto.Location, dto.IP);
            var now = DateTime.Now;

            var entry = new PrintLogEntry
            {
                Id = Guid.NewGuid().ToString("N"),
                Date = now,
                Type = "PartAcceptance",
                IP = dto.IP,
                Port = DefaultPrinterPort,
                AreaId = resolvedAreaId,
                Location = resolvedLocation,
                StkNumber = dto.STK,
                Pddm = dto.Pddm,
                PartNo = dto.PartNo,
                Qty = dto.Qty,
                Rak = dto.Rak,
                TryCount = 1,
                LastTryAt = now
            };

            byte[] data = Encoding.ASCII.GetBytes(tpcl);
            await SendAndLogAsync(entry, data, timeoutSeconds: 15, cancellationToken);
        }

        public async Task PrintSmtFinishAsync(PrintSmtFinish dto, CancellationToken cancellationToken = default)
        {
            string tpcl = BuildSmtFinishTpcl(dto);
            var (resolvedAreaId, resolvedLocation) = await ResolveLocationAsync(dto.AreaId, dto.Location, dto.IP);
            var now = DateTime.Now;

            var entry = new PrintLogEntry
            {
                Id = Guid.NewGuid().ToString("N"),
                Date = now,
                Type = "SmtFinish",
                IP = dto.IP,
                Port = DefaultPrinterPort,
                AreaId = resolvedAreaId,
                Location = resolvedLocation,
                LotNumber = dto.LotNumber,
                Model = dto.Model,
                Customer = dto.Customer,
                TryCount = 1,
                LastTryAt = now
            };

            byte[] data = Encoding.ASCII.GetBytes(tpcl);
            await SendAndLogAsync(entry, data, timeoutSeconds: 15, cancellationToken);
        }

        public async Task PrintRawAsync(string ip, int port, byte[] data, CancellationToken cancellationToken = default)
        {
            var (resolvedAreaId, resolvedLocation) = await ResolveLocationAsync(null, null, ip);
            var now = DateTime.Now;
            var entry = new PrintLogEntry
            {
                Id = Guid.NewGuid().ToString("N"),
                Date = now,
                Type = "Raw",
                IP = ip,
                Port = port,
                AreaId = resolvedAreaId,
                Location = resolvedLocation,
                RawDataBase64 = Convert.ToBase64String(data),
                TryCount = 1,
                LastTryAt = now
            };

            await SendAndLogAsync(entry, data, timeoutSeconds: 5, cancellationToken);
        }

        public async Task<PrintLogDto> ReprintAsync(string logId, CancellationToken cancellationToken = default)
        {
            if (_printLogService == null)
                throw new InvalidOperationException("Print log service is not configured.");

            var entry = await _printLogService.GetEntryByIdAsync(logId, cancellationToken);
            if (entry == null)
                throw new KeyNotFoundException($"Print log with ID '{logId}' not found.");

            var targetIp = entry.IP;
            if (string.IsNullOrWhiteSpace(targetIp))
                throw new ArgumentException("Printer IP is missing from the print log entry.");

            var port = entry.Port > 0 ? entry.Port : DefaultPrinterPort;
            var (data, timeoutSeconds) = BuildReprintPayload(entry, targetIp);

            entry.Port = port;
            entry.TryCount = (entry.TryCount < 1 ? 1 : entry.TryCount) + 1;
            entry.LastTryAt = DateTime.Now;
            entry.IsReprint = true;

            try
            {
                await SendBytesAsync(targetIp, port, data, timeoutSeconds, cancellationToken);
                entry.Status = "Success";
                entry.ErrorMessage = null;
                await SafeUpdateLogAsync(entry, cancellationToken);
                return PrintLogService.ToDto(entry);
            }
            catch (Exception ex)
            {
                entry.Status = "Failed";
                entry.ErrorMessage = ex.Message;
                await SafeUpdateLogAsync(entry, CancellationToken.None);
                throw;
            }
        }

        protected virtual async Task SendBytesAsync(
            string ip,
            int port,
            byte[] data,
            int timeoutSeconds,
            CancellationToken cancellationToken)
        {
            using TcpClient client = new();

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

            await client.ConnectAsync(ip, port, cts.Token);

            using NetworkStream stream = client.GetStream();
            await stream.WriteAsync(data, cts.Token);
            await stream.FlushAsync(cts.Token);
        }

        private static (byte[] Data, int TimeoutSeconds) BuildReprintPayload(PrintLogEntry entry, string targetIp)
        {
            return entry.Type switch
            {
                "PartAcceptance" => (
                    Encoding.ASCII.GetBytes(BuildPartAcceptanceTpcl(new PrintPartAcceptance
                    {
                        IP = targetIp,
                        AreaId = entry.AreaId,
                        Location = entry.Location,
                        STK = entry.StkNumber ?? string.Empty,
                        PartNo = entry.PartNo ?? "-",
                        Qty = entry.Qty ?? "0",
                        Pddm = entry.Pddm ?? "-",
                        Rak = entry.Rak ?? "-"
                    })),
                    15),

                "SmtFinish" => (
                    Encoding.ASCII.GetBytes(BuildSmtFinishTpcl(new PrintSmtFinish
                    {
                        IP = targetIp,
                        AreaId = entry.AreaId,
                        Location = entry.Location,
                        LotNumber = entry.LotNumber ?? string.Empty,
                        Model = entry.Model ?? "-",
                        Customer = entry.Customer ?? "-"
                    })),
                    15),

                "Custom" => (
                    Encoding.ASCII.GetBytes(entry.Content ?? throw new InvalidOperationException($"Print log '{entry.Id}' has no content to reprint.")),
                    15),

                "Raw" => (
                    Convert.FromBase64String(entry.RawDataBase64 ?? throw new InvalidOperationException($"Print log '{entry.Id}' has no raw payload to reprint.")),
                    5),

                _ => throw new ArgumentException($"Unsupported print log type '{entry.Type}'.")
            };
        }

        private async Task SendAndLogAsync(
            PrintLogEntry entry,
            byte[] data,
            int timeoutSeconds,
            CancellationToken cancellationToken)
        {
            try
            {
                await SendBytesAsync(entry.IP, entry.Port, data, timeoutSeconds, cancellationToken);
                entry.Status = "Success";
                await SafeAppendLogAsync(entry, cancellationToken);
            }
            catch (Exception ex)
            {
                entry.Status = "Failed";
                entry.ErrorMessage = ex.Message;
                await SafeAppendLogAsync(entry, CancellationToken.None);
                throw;
            }
        }

        private async Task SafeAppendLogAsync(PrintLogEntry entry, CancellationToken cancellationToken)
        {
            if (_printLogService == null)
                return;

            try
            {
                await _printLogService.AppendAsync(entry, cancellationToken);
            }
            catch (Exception ex)
            {
                // Never mask the actual print outcome if writing the log file fails.
                _logger?.LogWarning(ex, "Failed to write print log entry {PrintLogId}.", entry.Id);
            }
        }

        private async Task SafeUpdateLogAsync(PrintLogEntry entry, CancellationToken cancellationToken)
        {
            if (_printLogService == null)
                return;

            try
            {
                await _printLogService.UpdateAsync(entry, cancellationToken);
            }
            catch (Exception ex)
            {
                // Never mask the actual reprint outcome if updating the log file fails.
                _logger?.LogWarning(ex, "Failed to update print log entry {PrintLogId}.", entry.Id);
            }
        }

        private async Task<(int? AreaId, string? Location)> ResolveLocationAsync(int? areaId, string? location, string ip)
        {
            if (!string.IsNullOrWhiteSpace(location))
                return (areaId, location);

            if (_printerConfigRepository == null)
                return (areaId, null);

            try
            {
                var config = areaId.HasValue
                    ? await _printerConfigRepository.GetByAsync(pc => pc.AreaId == areaId.Value, "Area")
                    : await _printerConfigRepository.GetByAsync(pc => pc.IP == ip, "Area");

                if (config != null)
                    return (areaId ?? config.AreaId, config.Area?.Name);
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "Unable to resolve printer location for IP {PrinterIp}.", ip);
            }

            return (areaId, null);
        }

        private static string BuildPartAcceptanceTpcl(PrintPartAcceptance dto)
        {
            int qrX = 20;      // 2.0mm from left
            int qrY = 5;       // 2.0mm from top
            int cellWidth = 4; // dots per QR cell — bigger = larger QR

            int estimatedQrWidthIn01mm = 120;
            int gap = 10;
            int textX = qrX + estimatedQrWidthIn01mm + gap;
            int textYPDDM = qrY + 17;
            int textYPART = qrY + 42;
            int textYQTY = qrY + 67;
            int textYRAK = qrY + 92;
            int textYSTK = qrY + 117;

            string qrContent = $"{dto.STK};{dto.Pddm};{dto.Qty}";

            return
                "{D0181,0400,0151|}\r\n" +
                "{C|}\r\n" +
                $"{{XB00;{qrX:D4},{qrY:D4},T,L,{cellWidth:D2},A,0,M2={qrContent}|}}\r\n" +
                $"{{PC000;{textX:D4},{textYPDDM:D4},05,05,H,00,B={dto.Pddm}|}}\r\n" +
                $"{{PC000;{textX:D4},{textYPART:D4},05,05,H,00,B={dto.PartNo}|}}\r\n" +
                $"{{PC000;{textX:D4},{textYQTY:D4},05,05,H,00,B={dto.Qty}|}}\r\n" +
                $"{{PC000;{textX:D4},{textYRAK:D4},05,05,H,00,B={dto.Rak}|}}\r\n" +
                $"{{PC000;{textX:D4},{textYSTK:D4},05,05,H,00,B={dto.STK}|}}\r\n" +
                "{XS;I,0001,0000C5200|}\r\n" +
                "<xpml></page></xpml><xpml><end/></xpml>";
        }

        private static string BuildSmtFinishTpcl(PrintSmtFinish dto)
        {
            int qrX = 20;      // 2.0mm from left
            int qrY = 5;       // 2.0mm from top
            int cellWidth = 4; // dots per QR cell — bigger = larger QR

            int estimatedQrWidthIn01mm = 120;
            int gap = 10;
            int textX = qrX + estimatedQrWidthIn01mm + gap;
            int textYLot = qrY + 17;
            int textYModel = qrY + 42;
            int textYCustomer = qrY + 67;

            return
                "{D0181,0400,0151|}\r\n" +
                "{C|}\r\n" +
                $"{{XB00;{qrX:D4},{qrY:D4},T,L,{cellWidth:D2},A,0,M2={dto.LotNumber}|}}\r\n" +
                $"{{PC000;{textX:D4},{textYLot:D4},05,05,H,00,B={dto.LotNumber}|}}\r\n" +
                $"{{PC000;{textX:D4},{textYModel:D4},05,05,H,00,B={dto.Model}|}}\r\n" +
                $"{{PC000;{textX:D4},{textYCustomer:D4},05,05,H,00,B={dto.Customer}|}}\r\n" +
                "{XS;I,0001,0000C5200|}\r\n" +
                "<xpml></page></xpml><xpml><end/></xpml>";
        }
    }
}
