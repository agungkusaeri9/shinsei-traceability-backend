# AI Guide: Creating New Entities & Data Structures

This document serves as a strict blueprint for AI models (and developers) when creating new entities in the Shinsei Traceability System API. Follow these steps sequentially to ensure consistency, reliability, and adherence to the established architecture.

---

## 1. Step-by-Step Implementation Guide

### Step 1: Create the Entity (`Domain`)

**Location**: `ShinseiTraceabilitySystemApi.Domain/Entites/YourEntity.cs`
**Requirements**:

- Inherit from `BaseEntity<int>`.
- Use `[Table("lowercase_plural")]` attribute.
- Add properties with DataAnnotations (`[Required]`, `[MaxLength]`).
- **Do not** add navigation properties unless explicitly required by the relationship.

```csharp
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Domain.Entites;

[Table("your_entities")]
public class YourEntity : BaseEntity<int>
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = null!;

    [MaxLength(255)]
    public string? Description { get; set; }
}
```

### Step 2: Create DTO (`Application`)

**Location**: `ShinseiTraceabilitySystemApi.Application/Dtos/`

**File to Create**:

- `YourEntityDto.cs`

**Description**:

All DTOs related to `YourEntity` are consolidated into a single file for better organization and maintainability. This file contains separate DTO classes for response, creation, and update use cases.

**DTO Definitions**:

- **`YourEntityDto`**  
  Used for **responses**.  
  Includes:
  - `Id`
  - `CreatedAt`
  - `UpdatedAt`
  - Other properties required by the client

- **`YourEntityCreateDto`**  
  Used for **create operations**.  
  Excludes:
  - `Id`
  - `CreatedAt`
  - `UpdatedAt`  
    Notes:
  - No DataAnnotations (validation is handled in the Entity or Service layer)

- **`YourEntityUpdateDto`**  
  Used for **update operations**.  
  Excludes:
  - `Id`
  - `CreatedAt`
  - `UpdatedAt`  
    Notes:
  - No DataAnnotations

```csharp
// YourEntityDto.cs
public class YourEntityDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

// YourEntityCreateDto.cs & YourEntityUpdateDto.cs
public class YourEntityCreateDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
}
```

### Step 3: Create Filter (`Application`)

**Location**: `ShinseiTraceabilitySystemApi.Application/Filters/YourEntityFilter.cs`
**Requirements**:

- Inherit from `BaseFilter`.
- Add foreign keys if filtering by relationship is required (see "Relationship Filtering Logic" below).

```csharp
using ShinseiTraceabilitySystemApi.Application.Filters;

public class YourEntityFilter : BaseFilter
{
    // Add relation IDs here if needed, e.g., public int? ParentId { get; set; }
}
```

### Step 4: Create Repository Interface & Implementation (`Application` & `Infrastructure`)

**Interface**: `ShinseiTraceabilitySystemApi.Application/Interfaces/Repositories/IYourEntityRepository.cs`
**Implementation**: `ShinseiTraceabilitySystemApi.Infrastructure/Persistance/Repositories/YourEntityRepository.cs`

```csharp
// Interface
public interface IYourEntityRepository : IGenericRepository<YourEntity> { }

// Implementation
public class YourEntityRepository : GenericRepository<YourEntity>, IYourEntityRepository
{
    public YourEntityRepository(AppDbContext context) : base(context) { }
}
```

### Step 5: Create Service Interface & Implementation (`Application` & `Infrastructure`)

**Interface**: `ShinseiTraceabilitySystemApi.Application/Interfaces/Services/IYourEntityService.cs`
**Implementation**: `ShinseiTraceabilitySystemApi.Infrastructure/Services/YourEntityService.cs`

**Critical Logic**:

1.  **Duplicate Check (Create)**: Throw `InvalidCastException` if name exists.
2.  **Duplicate Check (Update)**: Throw `InvalidOperationException` if name exists (excluding self).
3.  **Not Found**: Throw `KeyNotFoundException`.
4.  **Pagination Logic**: Implement both `GetAllAsync` (paginated) and `GetAllWithoutPagination` (list).

```csharp
public class YourEntityService : IYourEntityService
{
    private readonly IYourEntityRepository _repository;

    public YourEntityService(IYourEntityRepository repository)
    {
        _repository = repository;
    }

    public async Task<PaginatedList<YourEntityDto>> GetAllAsync(YourEntityFilter filter)
    {
        var data = await _repository.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Id)
        );
        var dtoList = data.Items.Adapt<List<YourEntityDto>>();
        return new PaginatedList<YourEntityDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<List<YourEntityDto>> GetAllWithoutPagination(YourEntityFilter filter)
    {
        var data = await _repository.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Id)
        );
        return data.Adapt<List<YourEntityDto>>();
    }

    public async Task<YourEntityDto> CreateAsync(YourEntityCreateDto dto)
    {
        var entity = dto.Adapt<YourEntity>();
        var check = await _repository.GetByAsync(x => x.Name == entity.Name);
        if (check != null) throw new InvalidCastException("Entity already exists.");

        var saved = await _repository.AddAsync(entity);
        return saved.Adapt<YourEntityDto>();
    }

    public async Task<YourEntityDto?> UpdateAsync(int id, YourEntityUpdateDto dto)
    {
        var existing = await _repository.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("Entity not found.");

        var duplicate = await _repository.GetByAsync(x => x.Name == dto.Name && x.Id != id);
        if (duplicate != null) throw new InvalidOperationException("Entity with this name already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;
        var updated = await _repository.UpdateAsync(existing);
        return updated.Adapt<YourEntityDto>();
    }

    // Implement DeleteAsync and GetByIdAsync similarly...
}
```

### Step 6: Create Controller (`WebApi`)

**Location**: `ShinseiTraceabilitySystemApi.WebApi/Controllers/YourEntitiesController.cs`
**Requirements**:

- Use plural name for controller (`YourEntitiesController`).
- Inject Service.
- Use `ResponseFormatter`.
- Handle `Paginate` flag in `GetAll`.

```csharp
[Authorize]
[Route("api/[controller]")]
[ApiController]
public class YourEntitiesController : ControllerBase
{
    private readonly IYourEntityService _service;

    public YourEntitiesController(IYourEntityService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] YourEntityFilter filter)
    {
        if (filter.Paginate == false)
        {
            var data = await _service.GetAllWithoutPagination(filter);
            return ResponseFormatter.Success(data, "Retrieved successfully");
        }
        var result = await _service.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(result, "Retrieved successfully");
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _service.GetByIdAsync(id);
        return ResponseFormatter.Success(result, "Retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] YourEntityCreateDto dto)
    {
        var result = await _service.CreateAsync(dto);
        return ResponseFormatter.Success(result, "Created successfully");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] YourEntityUpdateDto dto)
    {
        var result = await _service.UpdateAsync(id, dto);
        return ResponseFormatter.Success(result, "Updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteAsync(id);
        return ResponseFormatter.Success(null, "Deleted successfully");
    }
}
```

### Step 7: Register Dependencies (`Infrastructure`)

**Location**: `ShinseiTraceabilitySystemApi.Infrastructure/Persistance/Extentions/DependencyInjection.cs`
**Action**: Add lines for Repository and Service in the `AddApplicationServices` method.

- **Repositories**: Place under `// --- Repository Registrations ---`
- **Services**: Place under `// --- Domain Services ---`

```csharp
// Domain Services
services.AddScoped<IYourEntityService, YourEntityService>();

// Repository Registrations
services.AddScoped<IYourEntityRepository, YourEntityRepository>();
```

### Step 8: Update DbContext (`Infrastructure`)

**Location**: `ShinseiTraceabilitySystemApi.Infrastructure/Persistance/AppDbContext.cs`
**Action**: Add `DbSet`.

```csharp
public DbSet<YourEntity> YourEntities { get; set; }
```

### Step 9: Create Migration

**Command**: `dotnet ef migrations add CreateYourEntityTable --project ShinseiTraceabilitySystemApi.Infrastructure --startup-project ShinseiTraceabilitySystemApi.WebApi`

### Step 10: Create Unit Tests (`Tests`)

**Location**: `ShinseiTraceabilitySystemApi.Tests/YourEntity/YourEntityServiceTests.cs`
**Requirements**:

- Mock Repository.
- Test `GetAllAsync` (Pagination).
- Test `CreateAsync` (Success & Duplicate Error).
- Test `UpdateAsync` (Success, Not Found, Duplicate Error).
- Test `DeleteAsync` (Success, Not Found).

---

## 2. Common Patterns & Rules

### Pagination Logic

- **Flag**: `filter.Paginate` (bool?) comes from `BaseFilter`. Default is `true`.
- **Controller Logic**:
  - If `Paginate == false` -> Call `GetAllWithoutPagination` -> Return `List<Dto>`.
  - If `Paginate == true/null` -> Call `GetAllAsync` -> Return `PaginatedList<Dto>`.

### Exception Mapping

| Exception                   | HTTP Status        | Scenario                     |
| --------------------------- | ------------------ | ---------------------------- |
| `KeyNotFoundException`      | 404 Not Found      | Entity ID not found in DB    |
| `InvalidCastException`      | 400 Bad Request    | Duplicate name during Create |
| `InvalidOperationException` | 400 Bad Request    | Duplicate name during Update |
| `Exception`                 | 500 Internal Error | General errors               |

### Naming Conventions

- **Tables**: Lowercase plural (e.g., `areas`, `racks`).
- **Controllers**: Plural (e.g., `AreasController`).
- **Services/Repos**: Singular (e.g., `AreaService`, `AreaRepository`).

### Relationship Filtering Logic

When an entity has a relationship (One-to-Many or Many-to-Many), you often need to filter by the related entity's ID.

#### 1. One-to-Many (e.g., SubRack belongs to Rack)

**Filter**: Add the foreign key to the filter.

```csharp
public class SubRackFilter : BaseFilter
{
    public int? RackId { get; set; }
}
```

**Service**: Apply the filter in `GetAllAsync` and `GetAllWithoutPagination`.

```csharp
var data = await _repository.GetPagedAsync(
    // ...
    filter: x => (string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search)) &&
                 (!filter.RackId.HasValue || x.RackId == filter.RackId),
    // ...
);
```

#### 2. Many-to-Many (e.g., Part has many Models)

**Filter**: Add the related entity ID to the filter.

```csharp
public class PartFilter : BaseFilter
{
    public int? ModelId { get; set; }
}
```

**Service**: Use `Any()` to check if the collection contains the ID.

```csharp
var data = await _repository.GetPagedAsync(
    // ...
    filter: x => (string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search)) &&
                 (!filter.ModelId.HasValue || x.Models.Any(m => m.Id == filter.ModelId)),
    // ...
);
```
