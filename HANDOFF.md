# Project Handoff

## Session Status

- **Repository:** Shinsei Traceability System API
- **Current branch:** `developers/fajar/smt`
- **Stack:** .NET 8 REST API, EF Core, MySQL, JWT, Mapster, FluentValidation, xUnit, Moq
- **Working tree:** eight source/test files are modified and uncommitted; `HANDOFF.md` is newly created by this handoff request.
- **Last verification:** the solution builds successfully in Release configuration. Focused tests for each recent change pass. The full test suite has not been run after all changes.

## Project Architecture

The solution follows Clean Architecture with dependencies pointing inward:

- `ShinseiTraceabilitySystemApi.Domain`
  - Entities are under `Entites/` (the spelling is intentional).
  - Enums and base entity types live here.
  - No dependency on the other projects.
- `ShinseiTraceabilitySystemApi.Application`
  - DTOs, filters, validators, mappings, repository interfaces, and service interfaces.
  - Depends on Domain.
- `ShinseiTraceabilitySystemApi.Infrastructure`
  - EF Core `AppDbContext`, repository implementations, service implementations, middleware, and DI registration.
  - Depends on Application.
- `ShinseiTraceabilitySystemApi.WebApi`
  - Thin controllers, JWT setup, Swagger, response formatting, and startup configuration.
  - Depends on Application and Infrastructure.
- `ShinseiTraceabilitySystemApi.Tests`
  - xUnit and Moq tests, generally organized by entity/service.

Typical request flow:

```text
Controller -> Infrastructure service -> Repository/DbContext -> MySQL
```

DTO mapping is primarily performed with Mapster, with explicit mapper methods where navigation-based calculations are required.

Important intentional folder spellings that must not be renamed:

- `Entites`
- `Persistance`
- `Extentions`
- `Middlewares`

## Original Session Requirements

The session evolved order, material-feeding, SMT, Assembly, delivery, dashboard, and part-batch workflows to support:

1. Multiple part batches and multiple orders under one lot.
2. `OrderPartStk` links created during material feeding.
3. Requirement-based order creation.
4. SMT registration and finish behavior for multi-order lots.
5. Explicit SMT and Assembly acceptance based on the latest part history.
6. Assembly finish and Finish Good delivery history.
7. Multiple boxes in one delivery request.
8. Product lookup by order lot and product-filtered order lookup.
9. Protection against integer overflow in material feeding and dashboard aggregation.
10. `PartBatchDto.LatestLocation` derived from the latest part history.
11. Prevention of delivered part batches moving backward to Assembly Register or Finish after a lot is rescanned.
12. Returning only currently used boxes from the box lookup by PO number.
13. Keeping the full solution and tests compiling while making the smallest complete changes.

## Important Constraints and Conventions

- Use `IGenericRepository<T>` where practical and follow existing repository/service patterns.
- Keep `Smt.OrderId`; the API accepts `LotNumber` and resolves the owning order through `OrderPartStk`.
- One `OrderParts` record can link to multiple `PartBatch` rows through `OrderPartStk`.
- Create `OrderPartStk` rows during `MaterialFeedingService.CreateAsync`.
- Exclude `.vscode/settings.json` from commits because it is local editor configuration.
- Use Conventional Commits in English and keep commits logically atomic.
- Main/PR target branch is `dev`.
- Do not rename the intentionally misspelled project folders listed above.
- New entity work should follow `NewDataReadme.md`.
- Service/repository registration belongs in:
  - `ShinseiTraceabilitySystemApi.Infrastructure/Persistance/Extentions/DependencyInjection.cs`
- Custom Mapster mappings must be registered manually in `Program.cs` when required.
- Service exceptions are mapped by `ErrorHandlingMiddleware`:
  - `ConflictException` / `InvalidOperationException` -> 409
  - `KeyNotFoundException` -> 404
  - `ArgumentException` -> 400
  - `UnauthorizedAccessException` -> 401
  - Other exceptions -> 500
- Controllers should remain thin and should not add local try/catch blocks.
- Validation failures return HTTP 422.
- Fixed production area IDs currently used by the workflows:
  - SMT: `3`
  - Assembly: `4`
  - Finish Good: `5`
- Latest part history is consistently determined by the highest `PartHistory.Id` in the changes made during this session.

## Key Decisions Made

### Order, material feeding, and SMT

- Keep `Smt.OrderId` to preserve exact ownership when one lot contains multiple orders.
- Resolve SMT orders from `LotNumber` plus `OrderPartStk` rather than requiring callers to know individual order IDs.
- Create one SMT row per part batch.
- Material feeding is append/upsert by order: only new batches create links, histories, and deficit changes.
- Preserve `OrderStatus.Partial` during SMT registration and completion.
- SMT registration requires each requested STK's latest history to be SMT area `3` with action `Acceptance`.
- SMT finish returns one response per distinct `OrderId`, even if an order has multiple SMT rows.
- SMT printer failures are rethrown and the database work is wrapped in `TransactionScope` so request-visible database changes roll back when printing fails.

### Assembly and delivery

- DTO-supplied Assembly STKs must have latest Assembly area `4` plus `Acceptance` history.
- SMT-derived STKs are not subject to the DTO-STK Assembly acceptance check.
- SMT-derived batches create Assembly history but do not create `Assy` rows.
- DTO-supplied batches create both `Assy` rows and Assembly history.
- Repeating finish for the same active box and lot produces a conflict instead of duplicate records.
- Delivery accepts multiple box names and requires all active box assignments to belong to one lot.
- `DeliveredAt == null` identifies active box assignments.
- Delivered batches must not move backward in history:
  - `CreateAsync` skips an Assembly `Register` history when the latest history is already `Delivered`.
  - `FinishAsync` skips an Assembly `Finish` history when the latest history is already `Delivered`.
  - `CreateDeliveredAsync` skips duplicate `Delivered` history when the latest history is already `Delivered`.
- The user explicitly selected **skip delivered STKs**, rather than rejecting the whole request. Non-delivered batches in the same lot continue normally.

### Part history and lookup behavior

- `PartBatchDto.LatestLocation` is nullable and comes from the latest `PartHistory.Area.Name`.
- Methods returning `PartBatchDto` must include `PartHistories.Area` and use `PartBatchMapper` when navigation-derived fields are needed.
- `CreateAsync` may correctly return `LatestLocation = null` because a newly created batch may not have history yet.
- `OrderService.GetByLotNumber` returns only STKs whose latest history is SMT area `3` plus `Acceptance`; an older SMT acceptance does not qualify if a newer history exists.
- `BoxService.GetByPONumberAsync` returns only boxes where `Box.Used == true`.

### Aggregation and overflow

- Quantity aggregates must use `long` when totals can exceed `int.MaxValue`.
- Existing integer entity columns remain unchanged where individual values are still safely represented as `int`.
- The dashboard has a dedicated STK-by-area query to avoid calculating unrelated summary metrics.

## Completed and Committed Work

The following commits were created during this session:

```text
6ede1d0 feat(assy): enforce acceptance and finish validation
fbe4069 feat(smt): enforce acceptance and reliable finish
090ac15 feat(part-batch): expose latest location
d541038 feat(order): filter lot parts by smt acceptance
b75df4c test: update service constructor fixtures
```

Earlier relevant commits already present on the branch include:

```text
b138b43 feat(smt): support multi-order lot processing
6937415 fix(dashboard): prevent quantity aggregation overflow
e6bf53d fix(material-feeding): prevent quantity sum overflow
d9ef2da feat(dashboard): track production area inventory
3155990 refactor(location): remove QR PDF export
8e19616 fix(smt): preserve partial order status
5afec52 feat(material-feeding): update existing order feeding
dd3a9f1 feat(assy): track part history and multi-box delivery
db95581 feat(order-lot): list products by lot
68ea140 feat(order): refine lot lookup and deficit response
```

### Major committed behavior

- Added many-to-many `Order` to `SmtPartFinish` support through `OrderAndSmtLot`.
- Added `OrderPartStk`, routing fields on `OrderParts`, EF relationships, and migration `20261006072619_AddOrderPartStksAndRouting`.
- Added requirement-based order creation.
- Added multi-order SMT registration and finish.
- Added SMT and Assembly acceptance endpoints and validation.
- Added Assembly finish and Finish Good delivery histories.
- Added multi-box delivery.
- Added order-lot product lookup and product-filtered order lookup.
- Added initial dashboard/material-feeding overflow fixes.
- Added `PartBatchDto.LatestLocation` for the main list/get paths.

## Current Uncommitted Work

At handoff time, these source/test files are modified and not committed:

```text
ShinseiTraceabilitySystemApi.Infrastructure/Services/AssyService.cs
ShinseiTraceabilitySystemApi.Infrastructure/Services/BoxService.cs
ShinseiTraceabilitySystemApi.Infrastructure/Services/DashboardService.cs
ShinseiTraceabilitySystemApi.Infrastructure/Services/PartBatchService.cs
ShinseiTraceabilitySystemApi.Tests/Assy/AssyAcceptanceServiceTests.cs
ShinseiTraceabilitySystemApi.Tests/Box/BoxServiceTests.cs
ShinseiTraceabilitySystemApi.Tests/Dashboard/DashboardServiceTests.cs
ShinseiTraceabilitySystemApi.Tests/PartBatch/PartBatchServiceTests.cs
```

`HANDOFF.md` is also new and untracked after this handoff is written.

### Uncommitted change: dashboard inbound trend overflow

Files:

- `ShinseiTraceabilitySystemApi.Infrastructure/Services/DashboardService.cs`
- `ShinseiTraceabilitySystemApi.Tests/Dashboard/DashboardServiceTests.cs`

Problem:

```csharp
g.Sum(pa => pa.PartBatch?.Quantity ?? 0)
```

This used `Enumerable.Sum` over `int`. A customer or supplier with yearly inbound quantity above `2,147,483,647` caused `OverflowException` in `GenerateInboundTrendAsync`.

Fix:

```csharp
g.Sum(pa => (long)(pa.PartBatch?.Quantity ?? 0))
```

Applied to both customer and supplier ranking. A regression test verifies a total of `3_000_000_000L`.

### Uncommitted change: remaining PartBatch latest-location paths

Files:

- `ShinseiTraceabilitySystemApi.Infrastructure/Services/PartBatchService.cs`
- `ShinseiTraceabilitySystemApi.Tests/PartBatch/PartBatchServiceTests.cs`

Changes:

- `GetByStkNumberAsync` now includes `PartHistories.Area`.
- `UpdateAsync` now loads the complete related data needed by `PartBatchMapper`.
- `UpdateAsync` uses `PartBatchMapper.ToPartBatchDto(updated)` instead of generic `Adapt<PartBatchDto>()`.
- Focused tests verify `LatestLocation == "SMT"` for STK lookup and update.

### Uncommitted change: delivered-history lifecycle protection

Files:

- `ShinseiTraceabilitySystemApi.Infrastructure/Services/AssyService.cs`
- `ShinseiTraceabilitySystemApi.Tests/Assy/AssyAcceptanceServiceTests.cs`

Changes:

- Assembly lot scans load `PartBatch.PartHistories`.
- `CreateAsync` excludes batches whose latest action is already `Delivered` from Register history creation.
- Shared `CreateLotPartHistoriesAsync` loads part histories and excludes already delivered batches, covering both `FinishAsync` and `CreateDeliveredAsync`.
- Focused tests verify that rescanning or finishing an already delivered batch does not create another history.

Important selected behavior:

- Do not fail the entire request.
- Skip only delivered batches.
- Continue processing non-delivered batches in the same lot.

### Uncommitted change: used box filter by PO

Files:

- `ShinseiTraceabilitySystemApi.Infrastructure/Services/BoxService.cs`
- `ShinseiTraceabilitySystemApi.Tests/Box/BoxServiceTests.cs`

`GetByPONumberAsync` now includes this repository filter:

```csharp
ab.Box != null &&
ab.Box.Used &&
ab.OrderLot.Orders.Any(order => order.OrderPOId == orderPO.Id)
```

A focused test confirms that an unused box associated with the same PO is excluded.

## API Behavior Added or Changed

### SMT acceptance

```http
POST /api/Smts/acceptance
```

Request:

```json
{
  "stkNumber": "STK-001"
}
```

Creates SMT area `3`, action `Acceptance`, remark `Accepted by SMT`. The previous latest history must be Warehouse 2/Receiving with `StockOut`.

### SMT registration

```http
POST /api/Smts
```

Current request shape:

```json
{
  "lotNumber": "LOT-001",
  "partBatchIds": [10, 11, 12],
  "productSelect": "PRODUCT-A"
}
```

All requested STKs must have latest SMT Acceptance history.

### SMT finish

Finishes all SMT rows and distinct orders under the lot. Returns one response per distinct order. Printer failure fails the request and rolls back database changes in the transaction.

### Assembly acceptance

```http
POST /api/Assy/Acceptance
```

Request:

```json
{
  "stkNumber": "STK-001"
}
```

Creates Assembly area `4`, action `Acceptance`, remark `Accepted by Assembly`. The previous latest history must be Warehouse 2/Receiving with `StockOut`.

### Assembly registration, finish, and delivery

```http
POST /api/Assy
POST /api/Assy/Finish
POST /api/Assy/Delivered
```

- DTO-supplied STKs require Assembly Acceptance.
- Delivered batches are skipped when a later scan attempts Register, Finish, or duplicate Delivered history.
- Delivery accepts multiple `BoxNames` and sets boxes back to `Used = false`.

### Order lot/product lookup

```http
GET /api/OrderLots/{lotNumber}
GET /api/Orders/lot?lotNumber=LOT-001&productId=10
```

The order lookup only returns STKs whose latest history is SMT area `3` plus `Acceptance`.

### Box lookup by PO

```http
GET /api/Boxes/by-po?poNumber=PO-001
```

Pending uncommitted behavior: returns only currently used boxes.

## Bugs Fixed During the Session

- Multi-order lot SMT registration and finish behavior.
- Duplicate tracking error caused by detached/tracked `OrderLot` instances in multi-entity SMT queries.
- Partial order status being overwritten by SMT transitions.
- Material feeding duplicate links/history/deficit updates.
- Integer overflow in material-feeding quantity aggregation.
- Integer overflow in dashboard quantity/trend aggregation.
- Dashboard STK-by-area endpoint performing unrelated calculations.
- Duplicate Assembly box finish and duplicate finish histories.
- Assembly delivery limited to one box.
- Missing Finish and Delivered part histories.
- Missing SMT and Assembly acceptance validation.
- SMT printer exceptions being swallowed while returning success.
- Duplicate SMT finish responses for multiple rows belonging to the same order.
- Part batch latest location missing because `PartHistories.Area` was not loaded or generic Mapster mapping bypassed the custom mapper.
- Delivered batches moving backward to Assembly Register or Finish after rescans.
- PO box lookup returning boxes that were no longer used.
- Stale unit test constructors after service dependencies changed.

## Current Logged-In User Mechanism

The current user ID is obtained through `ICurrentUserService`.

- `JwtService` writes the user ID to `ClaimTypes.NameIdentifier`.
- ASP.NET Core JWT authentication populates `HttpContext.User`.
- `CurrentUserService` reads the claim through `IHttpContextAccessor`.

Current implementation:

```csharp
var value = _httpContextAccessor.HttpContext?.User?
    .FindFirstValue(ClaimTypes.NameIdentifier);

return int.TryParse(value, out var id) && id > 0 ? id : 1;
```

Risk: missing or malformed authentication currently falls back to user ID `1`, which can incorrectly attribute activity. The safer future behavior is to throw `UnauthorizedAccessException`; this was discussed but not changed.

## Unresolved Issues and Risks

1. **Full test suite not run after all changes.**
   - Only focused tests and full solution builds were run.
2. **Current uncommitted work must be reviewed and committed.**
   - Four logical source changes and their tests are pending.
3. **Existing nullable warnings remain.**
   - `DashboardService.cs` around line 342.
   - `PartService.cs` around lines 94 and 119.
   - Some builds also report existing mapper nullable warnings.
4. **Current user fallback is unsafe.**
   - `CurrentUserService` returns user ID `1` when no valid claim exists.
5. **Physical printer operations cannot be rolled back.**
   - Database changes roll back on print failure, but a successful physical print followed by a later database failure cannot be undone.
6. **Fixed production area IDs are embedded in services.**
   - SMT `3`, Assembly `4`, Finish Good `5`. Environment data must preserve these IDs unless the implementation is changed to configuration or lookup.
7. **Delivered-batch behavior is skip, not conflict.**
   - This was an explicit user decision. Mixed lots can process non-delivered batches while silently skipping delivered ones.
8. **The full API flows have not been exercised against a real MySQL database and printer during this final phase.**
9. **Do not include `.vscode/settings.json` in future commits.**

## Exact Next Steps

1. Inspect the current working tree:

   ```bash
   git status --short
   git diff --check
   git diff --stat
   ```

2. Run the full solution build:

   ```bash
   dotnet build ShinseiTraceabilitySystemApi.sln -c Release
   ```

3. Run the full test suite:

   ```bash
   dotnet test ShinseiTraceabilitySystemApi.Tests/ShinseiTraceabilitySystemApi.Tests.csproj -c Release
   ```

4. If failures occur in older Assembly tests, verify whether their mocks still reflect the current repository calls and multi-box delivery API. Do not weaken production behavior to satisfy stale tests; update stale fixtures to the current interfaces.

5. Exercise the affected endpoints against a development database:

   ```text
   GET  /api/Dashboard/warehouse-summary
   GET  /api/PartBatches
   GET  /api/PartBatches/{id}
   GET  /api/PartBatches/by-stk/{stkNumber}   (confirm actual controller route)
   POST /api/Assy
   POST /api/Assy/Finish
   POST /api/Assy/Delivered
   GET  /api/Boxes/by-po?poNumber=...
   ```

6. Verify lifecycle behavior with a delivered STK:

   - Confirm latest history is Finish Good `Delivered`.
   - Rescan the lot through Assembly Create.
   - Finish another box for the lot.
   - Deliver another active box if the workflow permits it.
   - Confirm no later Register/Finish/duplicate Delivered history is created for the already delivered STK.

7. Stage and commit the pending work in logical groups. Suggested commits:

   ```bash
   git add -- \
     ShinseiTraceabilitySystemApi.Infrastructure/Services/DashboardService.cs \
     ShinseiTraceabilitySystemApi.Tests/Dashboard/DashboardServiceTests.cs
   git commit -m "fix(dashboard): prevent inbound trend overflow"

   git add -- \
     ShinseiTraceabilitySystemApi.Infrastructure/Services/PartBatchService.cs \
     ShinseiTraceabilitySystemApi.Tests/PartBatch/PartBatchServiceTests.cs
   git commit -m "fix(part-batch): populate latest location consistently"

   git add -- \
     ShinseiTraceabilitySystemApi.Infrastructure/Services/AssyService.cs \
     ShinseiTraceabilitySystemApi.Tests/Assy/AssyAcceptanceServiceTests.cs
   git commit -m "fix(assy): preserve delivered part history"

   git add -- \
     ShinseiTraceabilitySystemApi.Infrastructure/Services/BoxService.cs \
     ShinseiTraceabilitySystemApi.Tests/Box/BoxServiceTests.cs
   git commit -m "fix(box): filter po lookup to used boxes"
   ```

8. Decide whether `HANDOFF.md` should be committed. If yes, commit it separately:

   ```bash
   git add -- HANDOFF.md
   git commit -m "docs: add development handoff"
   ```

9. Confirm `.vscode/settings.json` is not staged:

   ```bash
   git status --short
   git diff --cached --name-only
   ```

10. Push only when requested:

    ```bash
    git push origin developers/fajar/smt
    ```

## Build, Test, Run, and Migration Commands

### Build

```bash
dotnet build ShinseiTraceabilitySystemApi.sln
dotnet build ShinseiTraceabilitySystemApi.sln -c Release
```

### Run API

```bash
dotnet run --project ShinseiTraceabilitySystemApi.WebApi
```

Swagger is available at `/swagger` in Development.

### Full tests

```bash
dotnet test
dotnet test ShinseiTraceabilitySystemApi.Tests/ShinseiTraceabilitySystemApi.Tests.csproj -c Release
```

### Focused tests used in the latest work

```bash
dotnet test ShinseiTraceabilitySystemApi.Tests/ShinseiTraceabilitySystemApi.Tests.csproj -c Release \
  --filter "FullyQualifiedName~DashboardServiceTests.GetWarehouseDashboardDataAsync_ShouldNotOverflowInboundTrendQuantities"

dotnet test ShinseiTraceabilitySystemApi.Tests/ShinseiTraceabilitySystemApi.Tests.csproj -c Release \
  --filter "FullyQualifiedName~PartBatchServiceTests.GetByStkNumberAsync_ShouldReturnLatestLocation|FullyQualifiedName~PartBatchServiceTests.UpdateAsync_ShouldReturnLatestLocation"

dotnet test ShinseiTraceabilitySystemApi.Tests/ShinseiTraceabilitySystemApi.Tests.csproj -c Release \
  --filter "FullyQualifiedName~AssyAcceptanceServiceTests.CreateAsync_WhenSmtBatchIsDelivered_DoesNotRegisterItAgain|FullyQualifiedName~AssyAcceptanceServiceTests.FinishAsync_WhenBatchIsDelivered_DoesNotCreateAnotherHistory"

dotnet test ShinseiTraceabilitySystemApi.Tests/ShinseiTraceabilitySystemApi.Tests.csproj -c Release \
  --filter "FullyQualifiedName~BoxServiceTests.GetByPONumberAsync_ReturnsOnlyUsedBoxes"
```

### EF Core migrations

Run from the repository root:

```bash
dotnet ef migrations add <Name> \
  --project ShinseiTraceabilitySystemApi.Infrastructure \
  --startup-project ShinseiTraceabilitySystemApi.WebApi

dotnet ef database update \
  --project ShinseiTraceabilitySystemApi.Infrastructure \
  --startup-project ShinseiTraceabilitySystemApi.WebApi
```

### Docker development environment

```bash
docker compose -f docker-compose.dev.yml up
```

The compose setup expects an external `global-network` and a MySQL host named `mysql-server`.

## Last Known Verification Results

The following were verified during this session:

- Full Release solution build succeeded after each recent feature/fix group.
- Dashboard inbound trend overflow regression test passed.
- PartBatch latest-location lookup/update tests passed: 2 tests.
- Assembly delivered-history tests passed: 2 tests.
- Box PO used-only filter test passed: 1 test.
- Earlier SMT/Assembly acceptance focused tests passed.

The final full suite still needs to be run.
