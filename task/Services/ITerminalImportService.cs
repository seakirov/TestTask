namespace task.Services;

public interface ITerminalImportService
{
    Task<int> ImportAsync(CancellationToken cancellationToken);
}
