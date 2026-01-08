using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShinseiTraceabilitySystemApi.Application.Extentions
{
    public class ConflictException : Exception
    {
        public object? ConflictingId { get; set; }
        public ConflictException(string message) : base(message)
        {
        }
        public ConflictException(string message, object conflictingId) : base(message)
        {
            ConflictingId = conflictingId;
        }
        public ConflictException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
