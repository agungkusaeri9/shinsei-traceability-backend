using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.UserTests;

public class UserServiceTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IPasswordHasherService> _passwordHasherMock;
    private readonly UserService _sut;

    public UserServiceTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _passwordHasherMock = new Mock<IPasswordHasherService>();
        _sut = new UserService(_userRepositoryMock.Object, _passwordHasherMock.Object);
    }

    [Fact]
    public async Task CreateAsync_WhenCodeOrUsernameExists_ThrowsException()
    {
        // Arrange
        var dto = new UserCreateDto
        {
            Name = "Test User",
            Code = "OP123",
            Username = "testuser",
            Password = "password",
            PasswordConfirmation = "password",
            RoleId = 1
        };

        _userRepositoryMock.Setup(x => x.GetByAsync(It.IsAny<Expression<Func<User, bool>>>(), ""))
            .ReturnsAsync(new User());

        // Act & Assert
        await Assert.ThrowsAsync<InvalidCastException>(() => _sut.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsync_WhenValid_CreatesUser()
    {
        // Arrange
        var dto = new UserCreateDto
        {
            Name = "Test User",
            Code = "OP123",
            Username = "testuser",
            Password = "password",
            PasswordConfirmation = "password",
            RoleId = 1
        };

        _userRepositoryMock.Setup(x => x.GetByAsync(It.IsAny<Expression<Func<User, bool>>>(), ""))
            .ReturnsAsync((User?)null); // No duplicate

        _passwordHasherMock.Setup(x => x.HashPassword(It.IsAny<string>()))
            .Returns("hashed_password");

        var createdUser = new User
        {
            Id = 1,
            Name = dto.Name,
            Code = dto.Code,
            Username = dto.Username,
            Role = new Role { Id = 1, Name = "Admin" }
        };

        _userRepositoryMock.Setup(x => x.AddAsync(It.IsAny<User>()))
            .ReturnsAsync(createdUser);

        _userRepositoryMock.Setup(x => x.GetByAsync(It.Is<Expression<Func<User, bool>>>(exp => true), "Role")) // For retrieval after save
             .ReturnsAsync(createdUser);


        // Act
        var result = await _sut.CreateAsync(dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(dto.Code, result.Code);
        Assert.Equal(dto.Username, result.Username);
    }

    [Fact]
    public async Task UpdateAsync_WhenCodeOrUsernameExistsOnOtherUser_ThrowsException()
    {
        // Arrange
        var id = 1;
        var dto = new UserUpdateDto
        {
            Name = "Updated User",
            Code = "OP123",
            Username = "updateduser",
            RoleId = 1
        };

        _userRepositoryMock.Setup(x => x.GetByIdAsync(id))
            .ReturnsAsync(new User { Id = id });

        _userRepositoryMock.Setup(x => x.GetByAsync(It.IsAny<Expression<Func<User, bool>>>(), ""))
            .ReturnsAsync(new User { Id = 2 }); // Duplicate found on another user

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.UpdateAsync(id, dto));
    }
}
