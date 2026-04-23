using task.Services;

namespace task;

public sealed class TerminalImportWorker : BackgroundService
{
    private static readonly string[] MoscowTimeZoneIds = ["Russian Standard Time", "Europe/Moscow"];
    private static readonly TimeZoneInfo MoscowTimeZone = ResolveMoscowTimeZone();
    private readonly ITerminalImportService _terminalImportService;
    private readonly ILogger<TerminalImportWorker> _logger;

    public TerminalImportWorker(
        ITerminalImportService terminalImportService,
        ILogger<TerminalImportWorker> logger)
    {
        _terminalImportService = terminalImportService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Сервис импорта терминалов запущен");

        await RunImportSafely(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var nowUtc = DateTimeOffset.UtcNow;
            var delay = GetDelayToNextRun(nowUtc);
            var nextRunMoscow = TimeZoneInfo.ConvertTime(nowUtc, MoscowTimeZone).Add(delay);

            _logger.LogInformation("Следующий запуск импорта запланирован на {NextRunMsk}", nextRunMoscow);

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            await RunImportSafely(stoppingToken);
        }

        _logger.LogInformation("Сервис импорта терминалов остановлен");
    }

    private async Task RunImportSafely(CancellationToken cancellationToken)
    {
        try
        {
            await _terminalImportService.ImportAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogInformation("Импорт остановлен по запросу завершения приложения");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Ошибка импорта: {Exception}", exception.Message);
        }
    }

    private static TimeSpan GetDelayToNextRun(DateTimeOffset utcNow)
    {
        var moscowNow = TimeZoneInfo.ConvertTime(utcNow, MoscowTimeZone);
        var nextRun = new DateTimeOffset(
            moscowNow.Year,
            moscowNow.Month,
            moscowNow.Day,
            2,
            0,
            0,
            moscowNow.Offset);

        if (moscowNow >= nextRun)
        {
            nextRun = nextRun.AddDays(1);
        }

        return nextRun - moscowNow;
    }

    private static TimeZoneInfo ResolveMoscowTimeZone()
    {
        foreach (var id in MoscowTimeZoneIds)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
                // Ignore and try the next value.
            }
        }

        return TimeZoneInfo.Local;
    }
}
