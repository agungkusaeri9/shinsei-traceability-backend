using Microsoft.AspNetCore.Http;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Dtos.Auth;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using System.Security.Cryptography;
namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepo;
        private readonly IJwtService _jwtService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IAuthRepository _authRepo;
        private readonly ICurrentUserService _currentUserService;
        public AuthService(IUserRepository userRepo, IJwtService jwtService, IHttpContextAccessor httpContextAccessor, IAuthRepository authRepo, ICurrentUserService currentUserService)
        {
            _userRepo = userRepo;
            _jwtService = jwtService;
            _httpContextAccessor = httpContextAccessor;
            _authRepo = authRepo;
            _currentUserService = currentUserService;
        }

        public async Task<LoginResponseDto> LoginAsync(LoginRequestDto dto)
        {
            var hasher = new PasswordHasherService();

            var user = await _userRepo.GetByAsync(
                x => x.Username == dto.Username,
                nameof(User.Role)
            );

            if (user == null)
                throw new InvalidOperationException("Username or password is invalid.");

            if (!hasher.VerifyPassword(user.Password, dto.Password))
                throw new InvalidOperationException("Username or password is invalid.");

            await _authRepo.RemoveRefreshTokensByUserIdAsync(user.Id);

            // ✅ generate ONCE
            var accessToken = _jwtService.GenerateToken(user);
            var refreshToken = GenerateRefreshToken();

            var ip = _httpContextAccessor.HttpContext?.Connection?.RemoteIpAddress?.ToString();
            var userAgent = _httpContextAccessor.HttpContext?.Request?.Headers["User-Agent"].ToString();

            var newRefreshToken = new RefreshToken
            {
                UserId = user.Id,
                Token = refreshToken.Token,
                ExpiresAt = refreshToken.ExpiresAt,
                IpAddress = ip,
                UserAgent = userAgent,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _authRepo.AddRefreshTokenAsync(newRefreshToken);

            return new LoginResponseDto
            {
                User = new UserSimpleDto
                {
                    Name = user.Name,
                    Code = user.Code,
                    Username = user.Username,
                    Role = user.Role!.Name
                },
                AccessToken = accessToken
            };
        }

        public async Task<UserPinSimpleDto> GetMeAsync()
        {
            var user = await _userRepo.GetByAsync(
                x => x.Id == _currentUserService.UserId,
                nameof(User.Role)
            );

            if (user == null)
                throw new InvalidOperationException("User not found");

            return new UserPinSimpleDto
            {
                Id = user.Id,
                Name = user.Name,
                Code = user.Code,
                Username = user.Username,
                Role = user.Role != null ? new RoleDto
                {
                    Id = user.Role.Id,
                    Name = user.Role.Name,
                    Description = user.Role.Description,
                    CreatedAt = user.Role.CreatedAt,
                    UpdatedAt = user.Role.UpdatedAt
                } : null,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt
            };
        }

        private (string Token, DateTime ExpiresAt) GenerateRefreshToken()
        {
            var randomBytes = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomBytes);

            string token = Convert.ToBase64String(randomBytes);
            DateTime expiresAt = DateTime.UtcNow.AddDays(7);

            return (token, expiresAt);
        }

    }
}
