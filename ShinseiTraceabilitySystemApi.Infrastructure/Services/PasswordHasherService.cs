using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;


namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class PasswordHasherService : IPasswordHasherService
    {
        private readonly PasswordHasher<object> _hasher = new();
        public string HashPassword(string? password)
        {
            return _hasher.HashPassword(null!, password!);
        }

        public bool VerifyPassword(string hashedPassword, string providePassword)
        {
            var result = _hasher.VerifyHashedPassword(null!, hashedPassword, providePassword);
            return result == PasswordVerificationResult.Success;
        }

        public string GenerateMd5(string input)
        {
            using var md5 = MD5.Create();
            var bytes = md5.ComputeHash(Encoding.UTF8.GetBytes(input));
            return BitConverter.ToString(bytes).Replace("-", "").ToLower();
        }
    }
}
