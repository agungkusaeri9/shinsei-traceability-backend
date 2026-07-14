using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class FileUrlService : IFileUrlService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public FileUrlService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public string? GetUrl(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return null;

            var request = _httpContextAccessor.HttpContext!.Request;

            return $"{request.Scheme}://{request.Host}{relativePath}";
        }
    }
}
