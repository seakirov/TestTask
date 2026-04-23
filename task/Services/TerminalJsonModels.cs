using System.Text.Json.Serialization;

namespace task.Services;

internal sealed class TerminalFileDto
{
    [JsonPropertyName("city")]
    public List<CityDto>? City { get; set; }
}

internal sealed class CityDto
{
    [JsonPropertyName("cityID")]
    public int? CityId { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("terminals")]
    public TerminalContainerDto? Terminals { get; set; }
}

internal sealed class TerminalContainerDto
{
    [JsonPropertyName("terminal")]
    public List<TerminalDto>? Terminal { get; set; }
}

internal sealed class TerminalDto
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("fullAddress")]
    public string? FullAddress { get; set; }

    [JsonPropertyName("address")]
    public string? Address { get; set; }

    [JsonPropertyName("latitude")]
    public string? Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public string? Longitude { get; set; }

    [JsonPropertyName("isPVZ")]
    public bool IsPvz { get; set; }

    [JsonPropertyName("isOffice")]
    public bool IsOffice { get; set; }

    [JsonPropertyName("phones")]
    public List<TerminalPhoneDto>? Phones { get; set; }

    [JsonPropertyName("calcSchedule")]
    public CalcScheduleDto? CalcSchedule { get; set; }
}

internal sealed class TerminalPhoneDto
{
    [JsonPropertyName("number")]
    public string? Number { get; set; }

    [JsonPropertyName("comment")]
    public string? Comment { get; set; }
}

internal sealed class CalcScheduleDto
{
    [JsonPropertyName("derival")]
    public string? Derival { get; set; }
}
