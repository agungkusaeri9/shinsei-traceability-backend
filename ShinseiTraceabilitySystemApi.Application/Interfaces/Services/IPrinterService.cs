namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IPrinterService
    {
        Task PrintAsync (string ip, int port, string content);
        Task PrintPartAcceptanceWh(string stkNumber, CancellationToken cancellationToken = default);
    }
}