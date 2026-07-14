using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IPhotoService
    {
        Task<string?> UploadAsync(
            IFormFile? file,
            string folder,
            CancellationToken cancellationToken = default);

        Task DeleteAsync(string? filePath);
        string? GetFileUrl(string? relativePath);
    }
}
