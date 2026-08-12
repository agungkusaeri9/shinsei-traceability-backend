using System.Net.Sockets;
using System.Text;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class PrinterService : IPrinterService
    {
        public async Task PrintAsync(string ip, int port, string content, CancellationToken cancellationToken = default)
        {
            using TcpClient client = new();
            
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(5)); // connection timeout
            
            await client.ConnectAsync(ip, port, cts.Token);

            using NetworkStream stream = client.GetStream();
            byte[] data = Encoding.ASCII.GetBytes(content);

            await stream.WriteAsync(data, cts.Token);
            await stream.FlushAsync(cts.Token);
        }

        public async Task PrintPartAcceptanceWh(string stkNumber, CancellationToken cancellationToken)
        {
            Console.WriteLine("Printing part acceptance processing...");
            try
            {
                Console.WriteLine("Printing succes...");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Printing part acceptance failed.", ex.ToString());
            }
        }

        public async Task PrintRawAsync(string ip, int port, byte[] data, CancellationToken cancellationToken = default)
        {
            using TcpClient client = new();
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(5));
            await client.ConnectAsync(ip, port, cts.Token);
            using NetworkStream stream = client.GetStream();
            await stream.WriteAsync(data, cts.Token);
            await stream.FlushAsync(cts.Token);
        }
    }
}