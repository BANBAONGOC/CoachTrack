using CoachTracker.DTOs.Responses;
using CoachTracker.Helpers;
using CoachTracker.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CoachTracker.Controllers;

[ApiController]
[Route("api/stats")]
public class StatsController : ControllerBase
{
    private readonly IStatsService _statsService;

    public StatsController(IStatsService statsService)
    {
        _statsService = statsService;
    }

    // Thống kê 12 tháng của 1 năm: GET /api/stats?year=2026 (bỏ trống = năm nay)
    [HttpGet]
    public async Task<ActionResult<StatsYearResponse>> GetYear([FromQuery] int? year)
    {
        return Ok(await _statsService.GetYearAsync(year ?? VnTime.Now.Year));
    }
}
