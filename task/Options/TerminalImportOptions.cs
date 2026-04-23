namespace task.Options;

public class TerminalImportOptions
{
    public const string SectionName = "TerminalImport";

    public string JsonRelativePath { get; set; } = "files/terminals.json";
    public int BatchSize { get; set; } = 1000;
    public string CountryCode { get; set; } = "RU";
}
