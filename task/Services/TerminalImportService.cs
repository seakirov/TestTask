using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using task.Data;
using task.Models;
using task.Options;

namespace task.Services;

public sealed class TerminalImportService : ITerminalImportService
{
    private const int DefaultBatchSize = 1000;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IWebHostEnvironment _environment;
    private readonly TerminalImportOptions _options;
    private readonly ILogger<TerminalImportService> _logger;

    public TerminalImportService(
        IServiceScopeFactory scopeFactory,
        IWebHostEnvironment environment,
        IOptions<TerminalImportOptions> options,
        ILogger<TerminalImportService> logger)
    {
        _scopeFactory = scopeFactory;
        _environment = environment;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<int> ImportAsync(CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var filePath = Path.Combine(_environment.ContentRootPath, _options.JsonRelativePath);
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"JSON file was not found by path '{filePath}'.", filePath);
        }

        await using var stream = File.OpenRead(filePath);
        var source = await JsonSerializer.DeserializeAsync<TerminalFileDto>(stream, JsonOptions, cancellationToken);
        var offices = BuildOfficeList(source);

        _logger.LogInformation("Загружено {Count} терминалов из JSON", offices.Count);

        await using var scope = _scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DellinDictionaryDbContext>();

        await dbContext.Database.EnsureCreatedAsync(cancellationToken);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var oldCount = await dbContext.Offices.CountAsync(cancellationToken);
        await dbContext.Offices.ExecuteDeleteAsync(cancellationToken);
        _logger.LogInformation("Удалено {OldCount} старых записей", oldCount);

        var batchSize = _options.BatchSize <= 0 ? DefaultBatchSize : _options.BatchSize;
        dbContext.ChangeTracker.AutoDetectChangesEnabled = false;
        try
        {
            foreach (var batch in offices.Chunk(batchSize))
            {
                await dbContext.Offices.AddRangeAsync(batch, cancellationToken);
                await dbContext.SaveChangesAsync(cancellationToken);
                dbContext.ChangeTracker.Clear();
            }
        }
        finally
        {
            dbContext.ChangeTracker.AutoDetectChangesEnabled = true;
        }

        await transaction.CommitAsync(cancellationToken);
        _logger.LogInformation("Сохранено {NewCount} новых терминалов", offices.Count);

        stopwatch.Stop();
        _logger.LogInformation("Импорт завершен за {DurationSeconds} сек", stopwatch.Elapsed.TotalSeconds);

        return offices.Count;
    }

    private List<Office> BuildOfficeList(TerminalFileDto? source)
    {
        var result = new List<Office>();
        if (source?.City is null || source.City.Count == 0)
        {
            return result;
        }

        foreach (var city in source.City)
        {
            if (!city.CityId.HasValue)
            {
                _logger.LogWarning("Пропущен город без cityID: {CityName}", city.Name);
                continue;
            }

            if (city.Terminals?.Terminal is null || city.Terminals.Terminal.Count == 0)
            {
                continue;
            }

            foreach (var terminal in city.Terminals.Terminal)
            {
                var (region, cityNameFromAddress) = ParseRegionAndCity(terminal.FullAddress);
                var cityName = string.IsNullOrWhiteSpace(city.Name) ? cityNameFromAddress : city.Name;
                var phones = terminal.Phones?
                    .Where(x => !string.IsNullOrWhiteSpace(x.Number))
                    .Select(x => new Phone
                    {
                        PhoneNumber = x.Number!.Trim(),
                        Additional = string.IsNullOrWhiteSpace(x.Comment) ? null : x.Comment.Trim()
                    })
                    .ToList() ?? [];

                result.Add(new Office
                {
                    Code = terminal.Id,
                    Uuid = terminal.Id,
                    Name = terminal.Name?.Trim() ?? string.Empty,
                    CityCode = city.CityId.Value,
                    CountryCode = _options.CountryCode,
                    Type = ResolveOfficeType(terminal),
                    Coordinates = new Coordinates
                    {
                        Latitude = ParseCoordinate(terminal.Latitude),
                        Longitude = ParseCoordinate(terminal.Longitude)
                    },
                    AddressRegion = region,
                    AddressCity = cityName?.Trim(),
                    AddressStreet = terminal.Address?.Trim(),
                    AddressHouseNumber = ExtractHouseNumber(terminal.FullAddress),
                    AddressApartment = ExtractApartment(terminal.FullAddress),
                    WorkTime = terminal.CalcSchedule?.Derival?.Trim() ?? string.Empty,
                    Phones = phones
                });
            }
        }

        return result;
    }

    private static double ParseCoordinate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return 0;
        }

        return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : 0;
    }

    private static OfficeType ResolveOfficeType(TerminalDto terminal)
    {
        if (terminal.IsPvz)
        {
            return OfficeType.PVZ;
        }

        if (!string.IsNullOrWhiteSpace(terminal.Name) &&
            terminal.Name.Contains("постамат", StringComparison.OrdinalIgnoreCase))
        {
            return OfficeType.POSTAMAT;
        }

        return OfficeType.WAREHOUSE;
    }

    private static (string? region, string? city) ParseRegionAndCity(string? fullAddress)
    {
        if (string.IsNullOrWhiteSpace(fullAddress))
        {
            return (null, null);
        }

        var parts = fullAddress
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length < 3)
        {
            return (null, null);
        }

        return (parts[1], parts[2]);
    }

    private static string? ExtractHouseNumber(string? fullAddress)
    {
        if (string.IsNullOrWhiteSpace(fullAddress))
        {
            return null;
        }

        var match = Regex.Match(
            fullAddress,
            @"дом\s*№\s*(?<house>[A-Za-zА-Яа-я0-9\-\/]+)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        return match.Success ? match.Groups["house"].Value : null;
    }

    private static int? ExtractApartment(string? fullAddress)
    {
        if (string.IsNullOrWhiteSpace(fullAddress))
        {
            return null;
        }

        var match = Regex.Match(
            fullAddress,
            @"(офис|кв\.?|квартира)\s*(?<apartment>\d+)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        return match.Success && int.TryParse(match.Groups["apartment"].Value, out var apartment)
            ? apartment
            : null;
    }
}
