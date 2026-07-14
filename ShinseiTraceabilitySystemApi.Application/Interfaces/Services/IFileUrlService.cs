using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IFileUrlService
    {
        string? GetUrl(string? relativePath);
    }
}
