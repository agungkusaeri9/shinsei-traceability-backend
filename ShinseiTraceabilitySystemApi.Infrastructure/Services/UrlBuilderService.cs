using Microsoft.AspNetCore.Http;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class UrlBuilderService : IUrlBuilderService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public UrlBuilderService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public string? BuildFullUrl(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return null;

            var request = _httpContextAccessor.HttpContext?.Request;
            if (request == null)
                return relativePath;

            return $"{request.Scheme}://{request.Host}{relativePath}";
        }
    }
}
