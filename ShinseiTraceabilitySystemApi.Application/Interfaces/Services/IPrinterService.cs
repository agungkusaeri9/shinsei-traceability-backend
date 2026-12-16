using ShinseiTraceabilitySystemApi.Application.Dtos;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IPrinterService
    {
        Task PrintAsync (string ip, int port, string content, CancellationToken cancellationToken = default);
        Task PrintPartAcceptanceAsync(PrintPartAcceptance dto, CancellationToken cancellationToken = default);
        Task PrintSmtFinishAsync(PrintSmtFinish dto, CancellationToken cancellationToken = default);
        Task PrintRawAsync(string ip, int port, byte[] data, CancellationToken cancellationToken = default);
        Task<PrintLogDto> ReprintAsync(string logId, CancellationToken cancellationToken = default);
    }
}