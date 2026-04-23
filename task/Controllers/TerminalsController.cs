using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using task.Data;
using task.Models;

namespace task.Controllers
{
    [Route("api/terminals")]
    [ApiController]
    public sealed class TerminalsController : ControllerBase
    {
        private readonly DellinDictionaryDbContext _dbContext;

        public TerminalsController(DellinDictionaryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet("offices")]
        public async Task<IActionResult> FindOfficesByCityAndRegion(
            [FromQuery] string city,
            [FromQuery] string region,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(region))
            {
                return BadRequest("Параметры city и region обязательны.");
            }

            var cityValue = city.Trim();
            var regionValue = region.Trim();
            var cityPattern = $"%{cityValue}%";
            var regionPattern = $"%{regionValue}%";

            var offices = await BuildCityRegionQuery(cityPattern, regionPattern)
                .Select(x => new OfficeDto(
                    x.Id,
                    x.Code,
                    x.Name,
                    x.CityCode,
                    x.Type,
                    x.AddressRegion,
                    x.AddressCity,
                    x.AddressStreet,
                    x.WorkTime))
                .ToListAsync(cancellationToken);

            return Ok(offices);
        }

        [HttpGet("city-code")]
        public async Task<IActionResult> FindCityCodeByCityAndRegion(
            [FromQuery] string city,
            [FromQuery] string region,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(region))
            {
                return BadRequest("Параметры city и region обязательны.");
            }

            var cityValue = city.Trim();
            var regionValue = region.Trim();
            var cityPattern = $"%{cityValue}%";
            var regionPattern = $"%{regionValue}%";

            var cityCode = await BuildCityRegionQuery(cityPattern, regionPattern)
                .Select(x => (int?)x.CityCode)
                .FirstOrDefaultAsync(cancellationToken);

            if (cityCode is null)
            {
                return NotFound("Город не найден.");
            }

            return Ok(cityCode.Value);
        }

        [HttpGet("offices/by-city-code")]
        public async Task<IActionResult> FindOfficesByCityCode(
            [FromQuery] int cityCode,
            CancellationToken cancellationToken)
        {
            var offices = await _dbContext.Offices
                .AsNoTracking()
                .Where(x => x.CityCode == cityCode)
                .Select(x => new OfficeDto(
                    x.Id,
                    x.Code,
                    x.Name,
                    x.CityCode,
                    x.Type,
                    x.AddressRegion,
                    x.AddressCity,
                    x.AddressStreet,
                    x.WorkTime))
                .ToListAsync(cancellationToken);

            return Ok(offices);
        }

        private IQueryable<Office> BuildCityRegionQuery(string cityPattern, string regionPattern)
        {
            return _dbContext.Offices
                .AsNoTracking()
                .Where(x =>
                    x.AddressCity != null &&
                    x.AddressRegion != null &&
                    EF.Functions.ILike(x.AddressCity, cityPattern) &&
                    EF.Functions.ILike(x.AddressRegion, regionPattern));
        }
    }

    public sealed record OfficeDto(
        int Id,
        string? Code,
        string Name,
        int CityCode,
        OfficeType? Type,
        string? AddressRegion,
        string? AddressCity,
        string? AddressStreet,
        string WorkTime);
}
