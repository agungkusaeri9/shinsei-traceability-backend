using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Diagnostics
{
    public static class DebugHelper
    {
        private static ILogger? _logger;

        public static void Init(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger("DebugHelper");
        }

        /// <summary>
        /// Dump data ke console dan logger (seperti dump() di Laravel).
        /// </summary>
        public static void Dump(object? data, string? title = null)
        {
            string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            string output = string.IsNullOrEmpty(title) ? json : $"{title}:\n{json}";

            _logger?.LogInformation(output);

            if (_logger == null)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("⚠️ DebugHelper belum di-init atau logger kosong");
                Console.ResetColor();
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine(output);
                Console.ResetColor();
            }
        }


        /// <summary>
        /// Dump data lalu hentikan eksekusi (seperti dd() di Laravel).
        /// </summary>
        public static void Stop(object? data, string? title = null)
        {
            Dump(data, title);
            throw new Exception("Execution stopped by DebugHelper.Stop()");
        }
    }
}
