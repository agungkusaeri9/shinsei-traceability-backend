using System.Net.Sockets;
using System.Text;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class PrinterService : IPrinterService
    {
        public async Task PrintAsync(string ip, int port, string content, CancellationToken cancellationToken = default)
        {
            using TcpClient client = new();
            
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(15)); // connection timeout
            
            await client.ConnectAsync(ip, port, cts.Token);

            using NetworkStream stream = client.GetStream();
            byte[] data = Encoding.ASCII.GetBytes(content);

            await stream.WriteAsync(data, cts.Token);
            await stream.FlushAsync(cts.Token);
        }

        public async Task PrintPartAcceptanceAsync(PrintPartAcceptance dto, CancellationToken cancellationToken = default)
        {
            int qrX = 10;      // 2.0mm from left
            int qrY = 5;      // 2.0mm from top
            int cellWidth = 3; // dots per QR cell — bigger = larger QR

            // Rough QR physical size estimate for text positioning:
            // "HELLO" is short -> likely Version 1-2 QR (~21-25 modules + quiet zone)
            // At 4 dots/cell, 8 dots/mm (203dpi) -> width ~ (25*4)/8*10 = 1250 (0.1mm units) = 12.5mm
            int estimatedQrWidthIn01mm = 110; // adjust after first print based on actual result
            int gap = 5; // 2mm gap
            int textX = qrX + estimatedQrWidthIn01mm + gap;
            int textYPDDM = qrY + 17; // rough vertical centering, adjust after first print
            int textYPART = qrY + 42;
            int textYQTY = qrY + 67;
            int textYRAK = qrY + 92;
            int textYSTK = qrY + 117;
            
            string qrContent = $"{dto.STK};{dto.Pddm};{dto.Qty};{dto.PartNo}";

            string tpcl =
                "{D0181,0400,0151|}\r\n" +
                "{C|}\r\n" +
                $"{{XB00;{qrX:D4},{qrY:D4},T,L,{cellWidth:D2},A,0,M2={qrContent}|}}\r\n" +
                $"{{PC000;{textX:D4},{textYPDDM:D4},05,05,H,00,B={dto.Pddm}|}}\r\n" + // PDDM
                $"{{PC000;{textX:D4},{textYPART:D4},05,05,H,00,B={dto.PartNo}|}}\r\n" + // PART NO
                $"{{PC000;{textX:D4},{textYQTY:D4},05,05,H,00,B={dto.Qty}|}}\r\n" + // QTY
                $"{{PC000;{textX:D4},{textYRAK:D4},05,05,H,00,B={dto.Rak}|}}\r\n" + // RAK
                $"{{PC000;{textX:D4},{textYSTK:D4},05,05,H,00,B={dto.STK}|}}\r\n" + // STK
                "{XS;I,0001,0000C5200|}\r\n" +
                "<xpml></page></xpml><xpml><end/></xpml>";

            await PrintAsync(dto.IP, 9100, tpcl, cancellationToken);
        }

        public async Task PrintSmtFinishAsync(PrintSmtFinish dto, CancellationToken cancellationToken = default)
        {
            int qrX = 20;      // 2.0mm from left
            int qrY = 5;      // 2.0mm from top
            int cellWidth = 4; // dots per QR cell — bigger = larger QR

            int estimatedQrWidthIn01mm = 120; // adjust after first print based on actual result
            int gap = 10; // 2mm gap
            int textX = qrX + estimatedQrWidthIn01mm + gap;
            int textYLot = qrY + 17;
            int textYModel = qrY + 42;
            int textYCustomer = qrY + 67;

            string tpcl =
                "{D0181,0400,0151|}\r\n" +
                "{C|}\r\n" +
                $"{{XB00;{qrX:D4},{qrY:D4},T,L,{cellWidth:D2},A,0,M2={dto.LotNumber}|}}\r\n" +
                $"{{PC000;{textX:D4},{textYLot:D4},05,05,H,00,B={dto.LotNumber}|}}\r\n" + // LOT NUMBER
                $"{{PC000;{textX:D4},{textYModel:D4},05,05,H,00,B={dto.Model}|}}\r\n" + // MODEL
                $"{{PC000;{textX:D4},{textYCustomer:D4},05,05,H,00,B={dto.Customer}|}}\r\n" + // CUSTOMER
                "{XS;I,0001,0000C5200|}\r\n" +
                "<xpml></page></xpml><xpml><end/></xpml>";

            await PrintAsync(dto.IP, 9100, tpcl, cancellationToken);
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