using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class PrintLogService : IPrintLogService
{
    private const string DateFileFormat = "yyyy-MM-dd";
    private const string LogFileExtension = ".jsonl";

    private static readonly ConcurrentDictionary<string, SemaphoreSlim> FileLocks = new(StringComparer.OrdinalIgnoreCase);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _printLogRoot;

    public PrintLogService(IWebHostEnvironment? environment = null, string? baseDirectory = null)
    {
        var root = !string.IsNullOrWhiteSpace(baseDirectory)
            ? baseDirectory
            : !string.IsNullOrWhiteSpace(environment?.ContentRootPath)
                ? environment.ContentRootPath
                : AppContext.BaseDirectory;

        _printLogRoot = Path.Combine(root, "logs-print");
    }

    public async Task AppendAsync(PrintLogEntry entry, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(entry.Id))
            entry.Id = Guid.NewGuid().ToString("N");

        if (entry.Date == default)
            entry.Date = DateTime.Now;

        if (entry.TryCount < 1)
            entry.TryCount = 1;

        entry.LastTryAt ??= entry.Date;

        var date = DateOnly.FromDateTime(entry.Date);
        var filePath = GetLogFilePath(date);
        var directory = Path.GetDirectoryName(filePath)!;
        Directory.CreateDirectory(directory);

        var line = JsonSerializer.Serialize(entry, JsonOptions) + Environment.NewLine;
        var fileLock = FileLocks.GetOrAdd(filePath, _ => new SemaphoreSlim(1, 1));

        await fileLock.WaitAsync(cancellationToken);
        try
        {
            await File.AppendAllTextAsync(filePath, line, Encoding.UTF8, cancellationToken);
        }
        finally
        {
            fileLock.Release();
        }
    }

    public async Task UpdateAsync(PrintLogEntry entry, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(entry.Id))
            throw new ArgumentException("Print log entry Id is required.", nameof(entry));

        if (entry.Date == default)
            entry.Date = DateTime.Now;

        var date = DateOnly.FromDateTime(entry.Date);
        var filePath = GetLogFilePath(date);
        var directory = Path.GetDirectoryName(filePath)!;
        Directory.CreateDirectory(directory);

        var serialized = JsonSerializer.Serialize(entry, JsonOptions);
        var fileLock = FileLocks.GetOrAdd(filePath, _ => new SemaphoreSlim(1, 1));

        await fileLock.WaitAsync(cancellationToken);
        try
        {
            var lines = File.Exists(filePath)
                ? (await File.ReadAllLinesAsync(filePath, Encoding.UTF8, cancellationToken)).ToList()
                : [];

            var updated = false;
            for (int i = 0; i < lines.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                    continue;

                try
                {
                    var existing = JsonSerializer.Deserialize<PrintLogEntry>(lines[i], JsonOptions);
                    if (existing != null && string.Equals(existing.Id, entry.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        lines[i] = serialized;
                        updated = true;
                        break;
                    }
                }
                catch (JsonException)
                {
                    // Preserve unparseable lines as-is.
                }
            }

            if (!updated)
                lines.Add(serialized);

            await File.WriteAllLinesAsync(filePath, lines, Encoding.UTF8, cancellationToken);
        }
        finally
        {
            fileLock.Release();
        }
    }

    public async Task<PaginatedList<PrintLogDto>> GetLogsAsync(PrintLogFilter filter, CancellationToken cancellationToken = default)
    {
        var filtered = await GetFilteredEntriesAsync(filter, cancellationToken);
        var total = filtered.Count;
        var totalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)filter.Limit);

        var items = filtered
            .Skip((filter.Page - 1) * filter.Limit)
            .Take(filter.Limit)
            .Select(ToDto)
            .ToList();

        return new PaginatedList<PrintLogDto>(items, filter.Page, filter.Limit, totalPages, total);
    }

    public async Task<List<PrintLogDto>> GetLogsWithoutPaginationAsync(PrintLogFilter filter, CancellationToken cancellationToken = default)
    {
        var filtered = await GetFilteredEntriesAsync(filter, cancellationToken);
        return filtered.Select(ToDto).ToList();
    }

    public async Task<PrintLogEntry?> GetEntryByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        // Check today's log first for the common reprint case.
        var today = DateOnly.FromDateTime(DateTime.Now);
        var todayEntries = await ReadEntriesForDateAsync(today, cancellationToken);
        var match = todayEntries.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase));
        if (match != null)
            return match;

        foreach (var candidateDate in GetAvailableDatesDescending().Where(d => d != today))
        {
            var entries = await ReadEntriesForDateAsync(candidateDate, cancellationToken);
            match = entries.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase));
            if (match != null)
                return match;
        }

        return null;
    }

    public static PrintLogDto ToDto(PrintLogEntry entry)
    {
        return new PrintLogDto
        {
            Id = entry.Id,
            Date = entry.Date,
            Status = entry.Status,
            Type = entry.Type,
            IP = entry.IP,
            Port = entry.Port,
            AreaId = entry.AreaId,
            Location = entry.Location,
            StkNumber = entry.StkNumber,
            Pddm = entry.Pddm,
            PartNo = entry.PartNo,
            Qty = entry.Qty,
            Rak = entry.Rak,
            LotNumber = entry.LotNumber,
            Model = entry.Model,
            Customer = entry.Customer,
            ErrorMessage = entry.ErrorMessage,
            TryCount = entry.TryCount < 1 ? 1 : entry.TryCount,
            LastTryAt = entry.LastTryAt ?? entry.Date,
            IsReprint = entry.IsReprint
        };
    }

    private async Task<List<PrintLogEntry>> GetFilteredEntriesAsync(PrintLogFilter filter, CancellationToken cancellationToken)
    {
        var targetDate = filter.Date ?? DateOnly.FromDateTime(DateTime.Now);
        var entries = await ReadEntriesForDateAsync(targetDate, cancellationToken);

        return entries
            .Where(x => MatchesFilter(x, filter))
            .OrderByDescending(x => x.Date)
            .ToList();
    }

    private static bool MatchesFilter(PrintLogEntry entry, PrintLogFilter filter)
    {
        if (filter.AreaId.HasValue && entry.AreaId != filter.AreaId.Value)
            return false;

        if (!string.IsNullOrWhiteSpace(filter.Location))
        {
            var locationFilter = filter.Location.Trim();
            var matchesLocation = ContainsIgnoreCase(entry.Location, locationFilter)
                || ContainsIgnoreCase(entry.Rak, locationFilter);
            if (!matchesLocation)
                return false;
        }

        if (!string.IsNullOrWhiteSpace(filter.Type) &&
            !ContainsIgnoreCase(entry.Type, filter.Type.Trim()))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            !string.Equals(entry.Status, filter.Status.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim();
            var matchesSearch = ContainsIgnoreCase(entry.Id, search)
                || ContainsIgnoreCase(entry.StkNumber, search)
                || ContainsIgnoreCase(entry.LotNumber, search)
                || ContainsIgnoreCase(entry.PartNo, search)
                || ContainsIgnoreCase(entry.Model, search)
                || ContainsIgnoreCase(entry.Customer, search)
                || ContainsIgnoreCase(entry.Location, search)
                || ContainsIgnoreCase(entry.Rak, search)
                || ContainsIgnoreCase(entry.IP, search)
                || ContainsIgnoreCase(entry.Type, search)
                || ContainsIgnoreCase(entry.Status, search)
                || ContainsIgnoreCase(entry.ErrorMessage, search);

            if (!matchesSearch)
                return false;
        }

        return true;
    }

    private static bool ContainsIgnoreCase(string? source, string value)
    {
        return !string.IsNullOrEmpty(source) &&
               source.Contains(value, StringComparison.OrdinalIgnoreCase);
    }

    private string GetLogFilePath(DateOnly date)
    {
        return Path.Combine(_printLogRoot, $"{date.ToString(DateFileFormat, CultureInfo.InvariantCulture)}{LogFileExtension}");
    }

    private async Task<List<PrintLogEntry>> ReadEntriesForDateAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var filePath = GetLogFilePath(date);
        if (!File.Exists(filePath))
            return [];

        var fileLock = FileLocks.GetOrAdd(filePath, _ => new SemaphoreSlim(1, 1));
        string[] lines;

        await fileLock.WaitAsync(cancellationToken);
        try
        {
            lines = await File.ReadAllLinesAsync(filePath, Encoding.UTF8, cancellationToken);
        }
        finally
        {
            fileLock.Release();
        }

        var entries = new List<PrintLogEntry>();
        // Iterate from newest line to oldest so equal timestamps keep latest-first order.
        for (int i = lines.Length - 1; i >= 0; i--)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
                continue;

            try
            {
                var entry = JsonSerializer.Deserialize<PrintLogEntry>(line, JsonOptions);
                if (entry != null)
                    entries.Add(entry);
            }
            catch (JsonException)
            {
                // Skip corrupted lines rather than failing the whole log query.
            }
        }

        return entries;
    }

    private List<DateOnly> GetAvailableDatesDescending()
    {
        if (!Directory.Exists(_printLogRoot))
            return [];

        var dates = new List<DateOnly>();
        foreach (var file in Directory.GetFiles(_printLogRoot, $"*{LogFileExtension}"))
        {
            var fileName = Path.GetFileNameWithoutExtension(file);
            if (DateOnly.TryParseExact(fileName, DateFileFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                dates.Add(parsed);
            }
        }

        dates.Sort((a, b) => b.CompareTo(a));
        return dates;
    }
}
