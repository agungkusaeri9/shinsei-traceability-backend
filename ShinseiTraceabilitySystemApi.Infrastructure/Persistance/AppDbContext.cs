using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using ShinseiTraceabilitySystemApi.Domain.Common;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance
{
    public class AppDbContext : DbContext
    {
        private readonly IHttpContextAccessor? _httpContextAccessor;
        private bool _isSavingActivityLogs;
        private HashSet<Type>? _logExcludedTypes;

        public AppDbContext(
            DbContextOptions<AppDbContext> options,
            IHttpContextAccessor? httpContextAccessor = null) : base(options)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public DbSet<ActivityLog> ActivityLogs { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Rack> Racks { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<Line> Lines { get; set; }
        public DbSet<Machine> Machines { get; set; }
        public DbSet<Part> Parts { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Maker> Makers { get; set; }
        public DbSet<SubRack> SubRacks { get; set; }
        public DbSet<Area> Areas { get; set; }
        public DbSet<ProductPart> ProductParts { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<OrderParts> OrderParts { get; set; }
        public DbSet<OrderPartStk> OrderPartStks { get; set; }
        public DbSet<PCBModel> PCBModels { get; set; }
        public DbSet<PartBatch> PartBatches { get; set; }
        public DbSet<PartAcceptance> PartAcceptances { get; set; }
        public DbSet<Location> Locations { get; set; }
        public DbSet<MaterialFeeding> MaterialFeedings { get; set; }
        public DbSet<MaterialFeedingItem> MaterialFeedingItems { get; set; }
        public DbSet<WhStockIn> WhStockIns { get; set; }

        public DbSet<STKNumberSequence> STKNumberSequences { get; set; }

        public DbSet<PartLocation> PartLocations { get; set; }
        public DbSet<PartArea> PartAreas { get; set; }


        // SMT Area
        public DbSet<PartHistory> PartHistories { get; set; }
        public DbSet<SmtPartRegister> SmtPartRegisters { get; set; }
        public DbSet<SmtPartFinish> SmtPartFinishes { get; set; }
        public DbSet<OrderAndSmtLot> OrderAndSmtLots { get; set; }
        public DbSet<OrderLot> OrderLots { get; set; }
        public DbSet<OrderPO> OrderPOs { get; set; }
        public DbSet<OrderPoLot> OrderPoLots { get; set; }
        public DbSet<OrderLotProduct> OrderLotProducts { get; set; }
        public DbSet<AssyRegister> AssyRegisters { get; set; }
        public DbSet<AssyFinish> AssyFinishes {get; set;}
        public DbSet<Assy> Assys { get; set; }
        public DbSet<AssyBox> AssyBoxes { get; set; }
        public DbSet<Smt> Smts {get; set;}
        public DbSet<PrinterConfig> PrinterConfigs { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }

        public IDisposable ExcludeActivityLogs(params Type[] types)
        {
            var previous = _logExcludedTypes;
            _logExcludedTypes = types.Length == 0 ? null : new HashSet<Type>(types);
            return new ActivityLogExclusionScope(this, previous);
        }

        private sealed class ActivityLogExclusionScope : IDisposable
        {
            private readonly AppDbContext _context;
            private readonly HashSet<Type>? _previous;

            public ActivityLogExclusionScope(AppDbContext context, HashSet<Type>? previous)
            {
                _context = context;
                _previous = previous;
            }

            public void Dispose() => _context._logExcludedTypes = _previous;
        }

        public async Task LogActivityAsync(
            string action,
            string reference,
            string? referenceId,
            string description,
            CancellationToken cancellationToken = default)
        {
            var (userId, username, roleName, endpoint, ipAddress, userAgent) = ResolveContextInfo();
            var now = DateTime.UtcNow;

            ActivityLogs.Add(new ActivityLog
            {
                UserId = userId,
                Username = username,
                RoleName = roleName,
                Action = action,
                Reference = reference,
                ReferenceId = referenceId,
                Description = description,
                Endpoint = endpoint,
                IpAddress = ipAddress,
                UserAgent = userAgent,
                CreatedAt = now,
                UpdatedAt = now
            });

            await SaveChangesAsync(cancellationToken);
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            if (_isSavingActivityLogs)
                return base.SaveChanges(acceptAllChangesOnSuccess);

            var pendingLogs = CapturePendingLogs();
            var result = base.SaveChanges(acceptAllChangesOnSuccess);

            if (pendingLogs.Count > 0)
            {
                try
                {
                    _isSavingActivityLogs = true;
                    var logs = BuildActivityLogs(pendingLogs);
                    if (logs.Count > 0)
                    {
                        ActivityLogs.AddRange(logs);
                        base.SaveChanges(acceptAllChangesOnSuccess);
                    }
                }
                finally
                {
                    _isSavingActivityLogs = false;
                }
            }

            return result;
        }

        public override async Task<int> SaveChangesAsync(
            bool acceptAllChangesOnSuccess,
            CancellationToken cancellationToken = default)
        {
            if (_isSavingActivityLogs)
                return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

            var pendingLogs = CapturePendingLogs();
            var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

            if (pendingLogs.Count > 0)
            {
                try
                {
                    _isSavingActivityLogs = true;
                    var logs = BuildActivityLogs(pendingLogs);
                    if (logs.Count > 0)
                    {
                        await ActivityLogs.AddRangeAsync(logs, cancellationToken);
                        await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
                    }
                }
                finally
                {
                    _isSavingActivityLogs = false;
                }
            }

            return result;
        }

        private List<PendingActivityEntry> CapturePendingLogs()
        {
            ChangeTracker.DetectChanges();
            var list = new List<PendingActivityEntry>();

            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                    continue;

                if (entry.Entity is ActivityLog or STKNumberSequence)
                    continue;

                if (entry.Entity is IActivityLogExcluded)
                    continue;

                if (_logExcludedTypes != null && _logExcludedTypes.Contains(entry.Entity.GetType()))
                    continue;

                if (entry.Entity is RefreshToken && entry.State != EntityState.Added)
                    continue;

                var item = new PendingActivityEntry
                {
                    Entry = entry,
                    InitialState = entry.State,
                    Reference = entry.Entity is RefreshToken ? "Auth" : entry.Metadata.ClrType.Name
                };

                if (entry.State == EntityState.Modified)
                {
                    item.ReferenceId = GetPrimaryKeyValue(entry, useOriginal: false);
                    item.OldValues = ExtractValues(entry, useOriginal: true);
                    item.NewValues = ExtractValues(entry, useOriginal: false);
                    item.ChangedColumns = GetChangedColumns(entry);
                }
                else if (entry.State == EntityState.Deleted)
                {
                    item.ReferenceId = GetPrimaryKeyValue(entry, useOriginal: true);
                    item.OldValues = ExtractValues(entry, useOriginal: true);
                }

                if (entry.Entity is PartAcceptance or WhStockIn)
                {
                    item.ReferenceId = ResolvePartBatchStkNumber(entry);
                }

                if (entry.Entity is MaterialFeeding or Domain.Entites.OrderParts)
                {
                    item.ReferenceId = ResolveOrderNumber(entry);
                }

                list.Add(item);
            }

            return list;
        }

        private List<ActivityLog> BuildActivityLogs(List<PendingActivityEntry> pendingEntries)
        {
            var (userId, username, roleName, endpoint, ipAddress, userAgent) = ResolveContextInfo();
            var now = DateTime.UtcNow;
            var logs = new List<ActivityLog>(pendingEntries.Count);

            foreach (var item in pendingEntries)
            {
                if (item.Entry.Entity is RefreshToken rt && item.InitialState == EntityState.Added)
                {
                    var trackedUser = ChangeTracker.Entries<User>()
                        .FirstOrDefault(u => u.Entity.Id == rt.UserId)?.Entity;
                    var loginUser = trackedUser?.Username ?? username;
                    var loginRole = trackedUser?.Role?.Name ?? roleName;
                    var actorName = !string.IsNullOrWhiteSpace(loginUser) ? loginUser : $"User#{rt.UserId}";

                    logs.Add(new ActivityLog
                    {
                        UserId = rt.UserId,
                        Username = loginUser,
                        RoleName = loginRole,
                        Action = "LOGIN",
                        Reference = "Auth",
                        ReferenceId = rt.UserId.ToString(),
                        Description = $"{actorName} melakukan LOGIN",
                        Raw = JsonSerializer.Serialize(new
                        {
                            rt.UserId,
                            Username = loginUser,
                            Role = loginRole,
                            rt.IpAddress,
                            rt.UserAgent,
                            rt.ExpiresAt
                        }),
                        Endpoint = endpoint,
                        IpAddress = rt.IpAddress ?? ipAddress,
                        UserAgent = rt.UserAgent ?? userAgent,
                        CreatedAt = now,
                        UpdatedAt = now
                    });
                    continue;
                }

                var action = item.InitialState switch
                {
                    EntityState.Added => "CREATE",
                    EntityState.Modified => "UPDATE",
                    EntityState.Deleted => "DELETE",
                    _ => "UNKNOWN"
                };

                var refId = item.ReferenceId
                    ?? (item.InitialState == EntityState.Added
                        ? GetPrimaryKeyValue(item.Entry, useOriginal: false)
                        : null);

                string? oldJson = item.OldValues != null ? JsonSerializer.Serialize(item.OldValues) : null;
                string? rawJson = item.InitialState switch
                {
                    EntityState.Added => JsonSerializer.Serialize(ExtractValues(item.Entry, useOriginal: false)),
                    EntityState.Modified => item.NewValues != null ? JsonSerializer.Serialize(item.NewValues) : null,
                    EntityState.Deleted => oldJson,
                    _ => null
                };

                var changedCols = item.ChangedColumns is { Count: > 0 }
                    ? string.Join(",", item.ChangedColumns)
                    : null;

                var actor = !string.IsNullOrWhiteSpace(username)
                    ? username
                    : (userId.HasValue ? $"User#{userId}" : "System");

                logs.Add(new ActivityLog
                {
                    UserId = userId,
                    Username = username,
                    RoleName = roleName,
                    Action = action,
                    Reference = item.Reference,
                    ReferenceId = refId,
                    Description = $"{actor} melakukan {action} pada {item.Reference} (ID: {refId ?? "-"})",
                    ChangedColumns = changedCols,
                    OldValues = oldJson,
                    Raw = rawJson,
                    Endpoint = endpoint,
                    IpAddress = ipAddress,
                    UserAgent = userAgent,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }

            return logs;
        }

        private (int? UserId, string? Username, string? RoleName, string? Endpoint, string? IpAddress, string? UserAgent) ResolveContextInfo()
        {
            var httpContext = _httpContextAccessor?.HttpContext;
            var user = httpContext?.User;

            int? userId = null;
            var idClaim = user?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(idClaim, out var parsedId) && parsedId > 0)
                userId = parsedId;

            var username = user?.FindFirstValue(ClaimTypes.Name);
            var roleName = user?.FindFirstValue(ClaimTypes.Role);

            if (userId.HasValue && string.IsNullOrWhiteSpace(username))
            {
                var tracked = ChangeTracker.Entries<User>()
                    .FirstOrDefault(u => u.Entity.Id == userId.Value)?.Entity;
                if (tracked != null)
                {
                    username = tracked.Username;
                    roleName ??= tracked.Role?.Name;
                }
                else
                {
                    var dbUser = Users.AsNoTracking()
                        .Where(u => u.Id == userId.Value)
                        .Select(u => new { u.Username, RoleName = u.Role != null ? u.Role.Name : null })
                        .FirstOrDefault();
                    if (dbUser != null)
                    {
                        username = dbUser.Username;
                        roleName ??= dbUser.RoleName;
                    }
                }
            }

            string? endpoint = httpContext != null
                ? $"{httpContext.Request.Method} {httpContext.Request.Path}"
                : null;
            string? ipAddress = httpContext?.Connection?.RemoteIpAddress?.ToString();
            string? userAgent = httpContext?.Request?.Headers["User-Agent"].ToString();

            return (userId, username, roleName, endpoint, ipAddress, userAgent);
        }

        private string? ResolvePartBatchStkNumber(EntityEntry entry)
        {
            var partBatchId = entry.Property("PartBatchId").CurrentValue as int?;
            if (partBatchId is null or <= 0) return null;

            var tracked = ChangeTracker.Entries<PartBatch>()
                .FirstOrDefault(e => e.Entity.Id == partBatchId.Value)?.Entity;
            if (tracked != null && !string.IsNullOrWhiteSpace(tracked.StkNumber))
                return tracked.StkNumber;

            return PartBatches.AsNoTracking()
                .Where(pb => pb.Id == partBatchId.Value)
                .Select(pb => pb.StkNumber)
                .FirstOrDefault();
        }

        private string? ResolveOrderNumber(EntityEntry entry)
        {
            string? navigationOrderNumber = entry.Entity switch
            {
                MaterialFeeding mf => mf.Order?.OrderNumber,
                Domain.Entites.OrderParts op => op.Order?.OrderNumber,
                _ => null
            };
            if (!string.IsNullOrWhiteSpace(navigationOrderNumber))
                return navigationOrderNumber;

            var orderId = entry.Property("OrderId").CurrentValue as int?;
            if (orderId is null or <= 0) return null;

            var tracked = ChangeTracker.Entries<Order>()
                .FirstOrDefault(e => e.Entity.Id == orderId.Value)?.Entity;
            if (tracked != null && !string.IsNullOrWhiteSpace(tracked.OrderNumber))
                return tracked.OrderNumber;

            return Orders.AsNoTracking()
                .Where(o => o.Id == orderId.Value)
                .Select(o => o.OrderNumber)
                .FirstOrDefault();
        }

        private static string? GetPrimaryKeyValue(EntityEntry entry, bool useOriginal)
        {
            var pkProps = entry.Properties.Where(p => p.Metadata.IsPrimaryKey()).ToList();
            if (pkProps.Count == 0) return null;
            if (pkProps.Count == 1)
            {
                var val = useOriginal ? pkProps[0].OriginalValue : pkProps[0].CurrentValue;
                return val?.ToString();
            }
            return string.Join("-", pkProps.Select(p => (useOriginal ? p.OriginalValue : p.CurrentValue)?.ToString()));
        }

        private static Dictionary<string, object?> ExtractValues(EntityEntry entry, bool useOriginal)
        {
            var dict = new Dictionary<string, object?>();
            foreach (var prop in entry.Properties)
            {
                var name = prop.Metadata.Name;
                if (IsSensitiveProperty(name))
                {
                    dict[name] = "***";
                    continue;
                }
                dict[name] = useOriginal ? prop.OriginalValue : prop.CurrentValue;
            }
            return dict;
        }

        private static List<string> GetChangedColumns(EntityEntry entry)
        {
            var changed = new List<string>();
            foreach (var prop in entry.Properties)
            {
                var name = prop.Metadata.Name;
                if (name is "UpdatedAt" or "CreatedAt") continue;
                if (!Equals(prop.OriginalValue, prop.CurrentValue))
                    changed.Add(name);
            }
            return changed;
        }

        private static bool IsSensitiveProperty(string propertyName)
        {
            return propertyName.Equals("Password", StringComparison.OrdinalIgnoreCase) ||
                   propertyName.Equals("Token", StringComparison.OrdinalIgnoreCase) ||
                   propertyName.Equals("ReplacedByToken", StringComparison.OrdinalIgnoreCase);
        }

        private sealed class PendingActivityEntry
        {
            public EntityEntry Entry { get; set; } = null!;
            public EntityState InitialState { get; set; }
            public string Reference { get; set; } = string.Empty;
            public string? ReferenceId { get; set; }
            public Dictionary<string, object?>? OldValues { get; set; }
            public Dictionary<string, object?>? NewValues { get; set; }
            public List<string>? ChangedColumns { get; set; }
        }
    }
}
