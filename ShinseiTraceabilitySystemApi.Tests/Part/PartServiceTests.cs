using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.Parts
{
    public class PartServiceTests
    {
        private static PartService CreateSut(
            Mock<IPartRepository> partRepositoryMock,
            Mock<IProductPartRepository>? productPartRepoMock = null,
            Mock<IOrderItemRepository>? orderItemRepoMock = null,
            Mock<IPartAreaRepository>? partAreaRepoMock = null,
            Mock<ILocationRepository>? locationRepoMock = null,
            Mock<IAreaRepository>? areaRepoMock = null,
            Mock<ISTKNumberSequenceRepository>? stkRepoMock = null,
            AppDbContext? dbContext = null)
        {
            if (dbContext == null)
            {
                var options = new DbContextOptionsBuilder<AppDbContext>()
                    .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                    .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                    .Options;
                dbContext = new AppDbContext(options);
            }

            return new PartService(
                dbContext,
                partRepositoryMock.Object,
                productPartRepoMock?.Object ?? new Mock<IProductPartRepository>().Object,
                orderItemRepoMock?.Object ?? new Mock<IOrderItemRepository>().Object,
                partAreaRepoMock?.Object ?? new Mock<IPartAreaRepository>().Object,
                locationRepoMock?.Object ?? new Mock<ILocationRepository>().Object,
                areaRepoMock?.Object ?? new Mock<IAreaRepository>().Object,
                stkRepoMock?.Object ?? new Mock<ISTKNumberSequenceRepository>().Object,
                new Mock<ISupplierRepository>().Object,
                new Mock<ICustomerService>().Object,
                new Mock<ISupplierService>().Object,
                NullLogger<PartService>.Instance
            );
        }

        [Fact]
        public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
        {
            var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
            var sut = CreateSut(partRepositoryMock);

            var filter = new PartFilter { Page = 2, Limit = 5, Search = "A" };
            var entities = new List<Part>
            {
                new() { Id = 10, Name = "A1", Code = "C100" },
                new() { Id = 11, Name = "A2", Code = "C200" }
            };
            var repoResult = new PaginatedList<Part>(entities, page: 2, limit: 5, totalPages: 3, total: 12);

            partRepositoryMock
                .Setup(r => r.GetPagedAsync(
                    filter.Page,
                    filter.Limit,
                    It.IsAny<Expression<Func<Part, bool>>?>(),
                    It.IsAny<Func<IQueryable<Part>, IOrderedQueryable<Part>>?>(),
                    It.IsAny<string>()))
                .ReturnsAsync(repoResult);

            var result = await sut.GetAllAsync(filter);

            Assert.NotNull(result);
            Assert.Equal(2, result.Page);
            Assert.Equal(5, result.Limit);
            Assert.Equal(3, result.TotalPages);
            Assert.Equal(12, result.Total);
            Assert.Equal(2, result.Items.Count);
            Assert.Equal(10, result.Items[0].Id);
            partRepositoryMock.VerifyAll();
        }

        [Fact]
        public async Task GetAllWithoutPagination_WhenCalled_ReturnsMappedList()
        {
            var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
            var sut = CreateSut(partRepositoryMock);

            var filter = new PartFilter { Search = "B" };
            var entities = new List<Part>
            {
                new() { Id = 20, Name = "B1", Code = "C150" },
                new() { Id = 21, Name = "B2", Code = "C250" }
            };

            partRepositoryMock
                .Setup(r => r.GetAllAsync(
                    It.IsAny<Expression<Func<Part, bool>>?>(),
                    It.IsAny<Func<IQueryable<Part>, IOrderedQueryable<Part>>?>(),
                    It.IsAny<string>(),
                    It.IsAny<bool>()))
                .ReturnsAsync(entities);

            var result = await sut.GetAllWithoutPagination(filter);

            Assert.NotNull(result);
            Assert.Equal(2, result.Count);
            Assert.Equal(20, result[0].Id);
            partRepositoryMock.VerifyAll();
        }

        [Fact]
        public async Task CreateAsync_WhenNameIsUnique_CreatesAndReturnsDto()
        {
            var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
            var locationRepoMock = new Mock<ILocationRepository>(MockBehavior.Strict);
            var sut = CreateSut(partRepositoryMock, locationRepoMock: locationRepoMock);

            var dto = new PartCreateDto { Name = "NewPart", Code = "C500" };
            var created = new Part { Id = 99, Name = "NewPart", Code = "C500" };

            partRepositoryMock
                .SetupSequence(r => r.GetByAsync(It.IsAny<Expression<Func<Part, bool>>>(), It.IsAny<string>()))
                .ReturnsAsync((Part?)null) // Unique duplicate check
                .ReturnsAsync(created);    // Final reload with includes

            partRepositoryMock
                .Setup(r => r.AddAsync(It.Is<Part>(x => x.Name == "NewPart" && x.Code == "C500")))
                .ReturnsAsync(created);

            var result = await sut.CreateAsync(dto);

            Assert.NotNull(result);
            Assert.Equal(99, result.Id);
            Assert.Equal("NewPart", result.Name);
            Assert.Equal("C500", result.Code);
            partRepositoryMock.VerifyAll();
        }

        [Fact]
        public async Task CreateAsync_WhenNameAlreadyExists_ThrowsInvalidOperationException()
        {
            var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
            var sut = CreateSut(partRepositoryMock);

            var dto = new PartCreateDto { Name = "Existing", Code = "C100" };
            var existing = new Part { Id = 1, Name = "Existing", Code = "C100" };

            partRepositoryMock
                .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Part, bool>>>(), It.IsAny<string>()))
                .ReturnsAsync(existing);

            await Assert.ThrowsAsync<InvalidOperationException>(() => sut.CreateAsync(dto));
            partRepositoryMock.Verify(r => r.GetByAsync(It.IsAny<Expression<Func<Part, bool>>>(), It.IsAny<string>()), Times.Once);
            partRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Part>()), Times.Never);
        }

        [Fact]
        public async Task GetByIdAsync_WhenFound_ReturnsDto()
        {
            var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
            var sut = CreateSut(partRepositoryMock);

            var entity = new Part { Id = 55, Name = "Found", Code = "C55" };
            partRepositoryMock
                .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Part, bool>>>(), It.IsAny<string>()))
                .ReturnsAsync(entity);

            var result = await sut.GetByIdAsync(55);

            Assert.NotNull(result);
            Assert.Equal(55, result!.Id);
            // Assert.Equal("Found", result.Name);
            partRepositoryMock.VerifyAll();
        }

        [Fact]
        public async Task GetByIdAsync_WhenNotFound_ThrowsKeyNotFoundException()
        {
            var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
            var sut = CreateSut(partRepositoryMock);

            partRepositoryMock
                .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Part, bool>>>(), It.IsAny<string>()))
                .ReturnsAsync((Part?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(999));
            partRepositoryMock.VerifyAll();
        }

        [Fact]
        public async Task UpdateAsync_WhenPartNotFound_ThrowsKeyNotFoundException()
        {
            var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
            var sut = CreateSut(partRepositoryMock);

            partRepositoryMock
                .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Part, bool>>>(), It.IsAny<string>()))
                .ReturnsAsync((Part?)null);

            var dto = new PartUpdateDto { Name = "Update", Code = "C200" };
            await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.UpdateAsync(10, dto));
        }

        [Fact]
        public async Task UpdateAsync_WhenNameDuplicate_ThrowsInvalidOperationException()
        {
            var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
            var sut = CreateSut(partRepositoryMock);

            var dto = new PartUpdateDto { Name = "Duplicate", Code = "C300" };
            var existing = new Part { Id = 10, Name = "Original", Code = "C100" };
            var other = new Part { Id = 11, Name = "Duplicate", Code = "C300" };

            partRepositoryMock
                .SetupSequence(r => r.GetByAsync(It.IsAny<Expression<Func<Part, bool>>>(), It.IsAny<string>()))
                .ReturnsAsync(existing)
                .ReturnsAsync(other);

            await Assert.ThrowsAsync<InvalidOperationException>(() => sut.UpdateAsync(10, dto));
        }

        [Fact]
        public async Task UpdateAsync_WhenValid_UpdatesAndReturnsDto()
        {
            var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
            var locationRepoMock = new Mock<ILocationRepository>(MockBehavior.Strict);
            var sut = CreateSut(partRepositoryMock, locationRepoMock: locationRepoMock);

            var dto = new PartUpdateDto { Name = "NewName", Code = "C900" };
            var existing = new Part { Id = 10, Name = "OldName", Code = "C100", UpdatedAt = DateTime.UtcNow.AddHours(-1) };
            var updated = new Part { Id = 10, Name = "NewName", Code = "C900", UpdatedAt = DateTime.UtcNow };

            partRepositoryMock
                .SetupSequence(r => r.GetByAsync(It.IsAny<Expression<Func<Part, bool>>>(), It.IsAny<string>()))
                .ReturnsAsync(existing)
                .ReturnsAsync((Part?)null) // Name duplicate check
                .ReturnsAsync(updated);    // Final saved query

            partRepositoryMock
                .Setup(r => r.UpdateAsync(It.Is<Part>(x =>
                    x.Id == 10 &&
                    x.Name == "NewName" &&
                    x.Code == "C900" &&
                    x.UpdatedAt != default)))
                .ReturnsAsync((Part r) => r);

            var result = await sut.UpdateAsync(10, dto);

            Assert.NotNull(result);
            Assert.Equal(10, result!.Id);
            Assert.Equal("NewName", result.Name);
            Assert.Equal("C900", result.Code);
            partRepositoryMock.VerifyAll();
        }

        [Fact]
        public async Task DeleteAsync_WhenFound_DeletesAndReturnsTrue()
        {
            var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
            var productPartRepoMock = new Mock<IProductPartRepository>(MockBehavior.Strict);
            var orderItemRepoMock = new Mock<IOrderItemRepository>(MockBehavior.Strict);
            var sut = CreateSut(partRepositoryMock, productPartRepoMock, orderItemRepoMock);

            var existing = new Part { Id = 5 };
            partRepositoryMock
                .Setup(r => r.GetByIdAsync(5))
                .ReturnsAsync(existing);

            productPartRepoMock
                .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<ProductPart, bool>>>()))
                .ReturnsAsync(false);

            partRepositoryMock
                .Setup(r => r.DeleteAsync(existing))
                .Returns(Task.CompletedTask);

            var result = await sut.DeleteAsync(5);

            Assert.True(result);
            partRepositoryMock.VerifyAll();
            productPartRepoMock.VerifyAll();
        }

        [Fact]
        public async Task DeleteAsync_WhenNotFound_ThrowsKeyNotFoundException()
        {
            var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
            var sut = CreateSut(partRepositoryMock);

            partRepositoryMock
                .Setup(r => r.GetByIdAsync(99))
                .ReturnsAsync((Part?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.DeleteAsync(99));
            partRepositoryMock.Verify(r => r.DeleteAsync(It.IsAny<Part>()), Times.Never);
        }

        [Fact]
        public async Task GenerateSTKAsync_WhenCalled_GeneratesNextSequenceAndReturnsResult()
        {
            var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
            var stkRepoMock = new Mock<ISTKNumberSequenceRepository>(MockBehavior.Strict);
            var sut = CreateSut(partRepositoryMock, stkRepoMock: stkRepoMock);

            var partCode = "C1";
            var part = new Part { Id = 1, Name = "TestPart", Code = partCode };
            part.PartLocations.Add(new PartLocation { LocationId = 1, Location = new Location { Name = "Loc1" } });
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var sequence = new STKNumberSequence { SequenceDate = today, LastSequence = 5 };

            partRepositoryMock.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Part, bool>>>(), ""))
                .ReturnsAsync(part);

            stkRepoMock.Setup(r => r.GetOrInitSequenceAsync(today))
                .ReturnsAsync(sequence);

            var stkNumber = await sut.GenerateSTKAsync(partCode);

            Assert.Equal($"STK{today:yyyyMMdd}{sequence.LastSequence:D4}", stkNumber);
            Assert.Equal(6, sequence.LastSequence);

            partRepositoryMock.VerifyAll();
            stkRepoMock.VerifyAll();
        }

        [Fact]
        public async Task GetAllWithoutPagination_WhenBarcodeMatchingHasMultipleParts_MatchesExactBarcodeMatchingOnly()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            await using var dbContext = new AppDbContext(options);
            dbContext.Parts.AddRange(
                new Part { Id = 1, Name = "10009-8F0A8", Code = "PDDM002677", BarcodeMatching = "10009-8F0A8" },
                new Part { Id = 2, Name = "ACJ2112M15", Code = "PDDM003210", BarcodeMatching = "ACJ2112M15" },
                new Part { Id = 3, Name = "PART-X", Code = "PDDM009999", BarcodeMatching = "949815-1430" },
                new Part { Id = 4, Name = "ERJP06J101V", Code = "PDDM002978", BarcodeMatching = null }
            );
            await dbContext.SaveChangesAsync();

            var partRepository = new PartRepository(dbContext);
            var sut = new PartService(
                dbContext,
                partRepository,
                new Mock<IProductPartRepository>().Object,
                new Mock<IOrderItemRepository>().Object,
                new Mock<IPartAreaRepository>().Object,
                new Mock<ILocationRepository>().Object,
                new Mock<IAreaRepository>().Object,
                new Mock<ISTKNumberSequenceRepository>().Object,
                new Mock<ISupplierRepository>().Object,
                new Mock<ICustomerService>().Object,
                new Mock<ISupplierService>().Object,
                NullLogger<PartService>.Instance
            );

            var filter = new PartFilter
            {
                BarcodeMatching = "IPJP261015002011                032296    PDDM003210                              ACJ2112 M15                             1000      JP                                                         949815-1430",
                Paginate = false
            };

            var result = await sut.GetAllWithoutPagination(filter);

            Assert.Equal(2, result.Count);
            Assert.Contains(result, p => p.BarcodeMatching == "ACJ2112M15");
            Assert.Contains(result, p => p.BarcodeMatching == "949815-1430");
            Assert.DoesNotContain(result, p => p.BarcodeMatching == "10009-8F0A8");
            Assert.DoesNotContain(result, p => p.PartNumber == "ERJP06J101V");
        }

        [Fact]
        public async Task GetAllAsync_WhenBarcodeMatchingHasMultipleParts_ReturnsPagedExactBarcodeMatching()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            await using var dbContext = new AppDbContext(options);
            dbContext.Parts.AddRange(
                new Part { Id = 1, Name = "PART-1", Code = "PAR001", BarcodeMatching = "AE949569-8870" },
                new Part { Id = 2, Name = "AE949569-8870", Code = "PAR002", BarcodeMatching = "AE949569-8870-EXTRA" }
            );
            await dbContext.SaveChangesAsync();

            var partRepository = new PartRepository(dbContext);
            var sut = new PartService(
                dbContext,
                partRepository,
                new Mock<IProductPartRepository>().Object,
                new Mock<IOrderItemRepository>().Object,
                new Mock<IPartAreaRepository>().Object,
                new Mock<ILocationRepository>().Object,
                new Mock<IAreaRepository>().Object,
                new Mock<ISTKNumberSequenceRepository>().Object,
                new Mock<ISupplierRepository>().Object,
                new Mock<ICustomerService>().Object,
                new Mock<ISupplierService>().Object,
                NullLogger<PartService>.Instance
            );

            var filter = new PartFilter
            {
                Page = 1,
                Limit = 10,
                BarcodeMatching = "PARTA;ae949569-8870;200;LOT1;2026"
            };

            var result = await sut.GetAllAsync(filter);

            Assert.Single(result.Items);
            Assert.Equal("AE949569-8870", result.Items[0].BarcodeMatching);
        }
    }
}
