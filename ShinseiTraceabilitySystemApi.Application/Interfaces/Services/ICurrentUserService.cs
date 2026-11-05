namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface ICurrentUserService
{
    int UserId { get; }
    string? Username { get; }
    string? RoleName { get; }
}
