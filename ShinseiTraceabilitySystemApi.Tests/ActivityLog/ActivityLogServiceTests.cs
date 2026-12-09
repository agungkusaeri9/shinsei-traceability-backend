using System.Linq.Expressions;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;

namespace ShinseiTraceabilitySystemApi.Tests.ActivityLogs;

public class ActivityLogServiceTests
{
    private static ActivityLogService CreateSut(Mock<IActivityLogRepository> repoMock)
    {
        return new ActivityLogService(repoMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var repoMock = new Mock<IActivityLogRepository>(MockBehavior.Strict);
        var sut = CreateSut(repoMock);

        var filter = new ActivityLogFilter { Page = 1, Limit = 10, Reference = "Area" };
        var entities = new List<ActivityLog>
        {
            new()
            {
                Id = 1,
                UserId = 5,
                Username = "admin",
                RoleName = "Admin",
                Action = "CREATE",
                Reference = "Area",
                ReferenceId = "10",
                Description = "admin melakukan CREATE pada Area (ID: 10)",
                Raw = "{\"Id\":10,\"Name\":\"Warehouse 1\"}"
            }
        };
        var paged = new PaginatedList<ActivityLog>(entities, 1, 10, 1, 1);

        repoMock
            .Setup(r => r.GetPagedAsync(
                1,
                10,
                It.IsAny<Expression<Func<ActivityLog, bool>>?>(),
                It.IsAny<Func<IQueryable<ActivityLog>, IOrderedQueryable<ActivityLog>>?>(),
                It.IsAny<string>()))
            .ReturnsAsync(paged);

        var result = await sut.GetAllAsync(filter);

        Assert.NotNull(result);
        Assert.Single(result.Items);
        Assert.Equal("admin", result.Items[0].Username);
        Assert.Equal("Area", result.Items[0].Reference);
        Assert.Equal("10", result.Items[0].ReferenceId);
        Assert.Equal("CREATE", result.Items[0].Action);
        repoMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsDetailDto()
    {
        var repoMock = new Mock<IActivityLogRepository>(MockBehavior.Strict);
        var sut = CreateSut(repoMock);

        var entity = new ActivityLog
        {
            Id = 7,
            UserId = 2,
            Username = "operator1",
            RoleName = "Operator",
            Action = "UPDATE",
            Reference = "Part",
            ReferenceId = "99",
            ChangedColumns = "Name",
            OldValues = "{\"Name\":\"Old\"}",
            Raw = "{\"Name\":\"New\"}",
            Endpoint = "PUT /api/Parts/99",
            IpAddress = "127.0.0.1",
            UserAgent = "TestAgent"
        };

        repoMock.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(entity);

        var result = await sut.GetByIdAsync(7);

        Assert.NotNull(result);
        Assert.Equal(7, result.Id);
        Assert.Equal(2, result.UserId);
        Assert.Equal("operator1", result.Username);
        Assert.Equal("Part", result.Reference);
        Assert.Equal("99", result.ReferenceId);
        Assert.Equal("{\"Name\":\"Old\"}", result.OldValues);
        Assert.Equal("{\"Name\":\"New\"}", result.Raw);
        Assert.Equal("TestAgent", result.UserAgent);
        repoMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var repoMock = new Mock<IActivityLogRepository>(MockBehavior.Strict);
        var sut = CreateSut(repoMock);

        repoMock.Setup(r => r.GetByIdAsync(404)).ReturnsAsync((ActivityLog?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(404));
        repoMock.VerifyAll();
    }

    [Fact]
    public async Task AppDbContext_SaveChangesAsync_AutomaticallyCapturesCreateUpdateDeleteWithUserAndMasksSecrets()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Method = "POST";
        httpContext.Request.Path = "/api/Users";
        httpContext.Request.Headers["User-Agent"] = "UnitTestAgent";
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "42"),
            new Claim(ClaimTypes.Name, "superadmin"),
            new Claim(ClaimTypes.Role, "Admin")
        }, "TestAuth"));

        var accessorMock = new Mock<IHttpContextAccessor>();
        accessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new AppDbContext(options, accessorMock.Object);

        var user = new ShinseiTraceabilitySystemApi.Domain.Entites.User
        {
            Name = "Budi",
            Code = "OP001",
            Username = "budi",
            Password = "SecretHashPassword123",
            RoleId = 1
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        user.Name = "Budi Updated";
        await db.SaveChangesAsync();

        db.Users.Remove(user);
        await db.SaveChangesAsync();

        var logs = await db.ActivityLogs.OrderBy(x => x.Id).ToListAsync();
        Assert.Equal(3, logs.Count);

        var createLog = logs[0];
        Assert.Equal("CREATE", createLog.Action);
        Assert.Equal(DateTimeKind.Utc, createLog.CreatedAt.Kind);
        Assert.Equal("User", createLog.Reference);
        Assert.Equal(user.Id.ToString(), createLog.ReferenceId);
        Assert.Equal(42, createLog.UserId);
        Assert.Equal("superadmin", createLog.Username);
        Assert.Equal("Admin", createLog.RoleName);
        Assert.Equal("POST /api/Users", createLog.Endpoint);
        Assert.NotNull(createLog.Raw);
        Assert.DoesNotContain("SecretHashPassword123", createLog.Raw);
        Assert.Contains("***", createLog.Raw);

        var updateLog = logs[1];
        Assert.Equal("UPDATE", updateLog.Action);
        Assert.Equal("User", updateLog.Reference);
        Assert.Equal("Name", updateLog.ChangedColumns);
        Assert.Contains("Budi", updateLog.OldValues);
        Assert.Contains("Budi Updated", updateLog.Raw);

        var deleteLog = logs[2];
        Assert.Equal("DELETE", deleteLog.Action);
        Assert.Equal("User", deleteLog.Reference);
        Assert.Equal(user.Id.ToString(), deleteLog.ReferenceId);
        Assert.Contains("Budi Updated", deleteLog.Raw);
    }

    [Fact]
    public async Task AppDbContext_ExcludeActivityLogs_SuppressesListedTypesAndMaterialFeedingUsesOrderNumber()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new AppDbContext(options);

        using (db.ExcludeActivityLogs(typeof(Order)))
        {
            var order = new Order
            {
                OrderNumber = "ORD-001",
                OrderPoLotId = 1,
                PCBModelFace = 'A',
                OrderType = "Normal"
            };
            db.Orders.Add(order);
            await db.SaveChangesAsync();

            db.MaterialFeedings.Add(new MaterialFeeding
            {
                OrderId = order.Id,
                ProcessedDate = DateTime.UtcNow,
                WorkerId = 1
            });
            await db.SaveChangesAsync();
        }

        var logs = await db.ActivityLogs.OrderBy(x => x.Id).ToListAsync();
        var log = Assert.Single(logs);
        Assert.Equal("MaterialFeeding", log.Reference);
        Assert.Equal("ORD-001", log.ReferenceId);
    }

    [Fact]
    public async Task AppDbContext_OrderPartsOnly_UsesOrderNumberAsReferenceId()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new AppDbContext(options);

        using (db.ExcludeActivityLogs(typeof(Order), typeof(OrderPO), typeof(OrderLot), typeof(OrderPoLot)))
        {
            var order = new Order
            {
                OrderNumber = "ORD-002",
                OrderPoLotId = 1,
                PCBModelFace = 'A',
                OrderType = "PART",
                OrderParts = new List<OrderParts>
                {
                    new() { PartId = 1, PartCount = 10, Deficit = 10 }
                }
            };
            db.Orders.Add(order);
            await db.SaveChangesAsync();
        }

        var logs = await db.ActivityLogs.OrderBy(x => x.Id).ToListAsync();
        var log = Assert.Single(logs);
        Assert.Equal("OrderParts", log.Reference);
        Assert.Equal("ORD-002", log.ReferenceId);
    }

    [Fact]
    public async Task AppDbContext_LogActivityAsync_StoresReferenceId()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new AppDbContext(options);

        await db.LogActivityAsync("ACCEPTANCE", "SMT", "STK-001", "Accepted by SMT");

        var log = Assert.Single(await db.ActivityLogs.ToListAsync());
        Assert.Equal("ACCEPTANCE", log.Action);
        Assert.Equal("SMT", log.Reference);
        Assert.Equal("STK-001", log.ReferenceId);
    }
}
