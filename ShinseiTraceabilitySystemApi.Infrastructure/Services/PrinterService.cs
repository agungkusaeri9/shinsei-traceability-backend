using System.Net.Sockets;
using System.Text;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class PrinterService : IPrinterService
    {
        public async Task PrintAsync(string ip, int port, string content)
        {
            using TcpClient client = new ();
            await client.ConnectAsync(ip, port);

            using NetworkStream stream = client.GetStream();
            byte[] data = Encoding.ASCII.GetBytes(content);

            await stream.WriteAsync(data);
            await stream.FlushAsync();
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
    }
}