using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

public static class UserMapper
{
    public static UserDto ToUserDto(this User user)
    {
        return new UserDto
        {
            Id = user.Id,
            Name = user.Name,
            Code = user.Code,
            Username = user.Username,
            Role = user.Role ?? new Role(),
            CreatedAt = user.CreatedAt
        };
    }

    public static UserPinSimpleDto ToUserPinSimpleDto(this User user)
    {
        return new UserPinSimpleDto
        {
            Id = user.Id,
            Name = user.Name,
            Code = user.Code,
            Username = user.Username,
            Role = user.Role == null
                ? null
                : new RoleDto
                {
                    Id = user.Role.Id,
                    Name = user.Role.Name
                },
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }
}