namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IPrinterService
    {
        Task PrintAsync (string ip, int port, string content, CancellationToken cancellationToken = default);
        Task PrintPartAcceptanceWh(string stkNumber, CancellationToken cancellationToken = default);
        Task PrintRawAsync(string ip, int port, byte[] data, CancellationToken cancellationToken = default);
    }
}