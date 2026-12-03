using CoachTracker.DTOs.Requests;
using CoachTracker.DTOs.Responses;
using CoachTracker.Helpers;
using CoachTracker.Models;
using CoachTracker.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CoachTracker.Controllers;

[ApiController]
[Route("api/monthly-attendance")]
public class MonthlyAttendanceController : ControllerBase
{
    private readonly IMonthlyAttendanceService _service;

    public MonthlyAttendanceController(IMonthlyAttendanceService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<MonthlyCell>>> GetByMonth([FromQuery] string? monthKey)
    {
        monthKey = MonthKeyHelper.Normalize(monthKey);

        return Ok(await _service.GetByMonthAsync(monthKey));
    }

    [HttpPut("cell")]
    public async Task<IActionResult> UpsertCell([FromBody] UpsertMonthlyCellRequest request)
    {
        var saved = await _service.UpsertCellAsync(request);
        return Ok(new { success = true, cell = saved });
    }

    [HttpPatch("toggle-status")]
    public async Task<IActionResult> ToggleStatus([FromBody] ToggleStatusRequest request)
    {
        var updated = await _service.ToggleStatusAsync(request);
        if (updated == null) return NotFound();
        return Ok(new { success = true, cell = updated });
    }

    [HttpDelete("row")]
    public async Task<IActionResult> DeleteRow([FromQuery] string? monthKey, [FromQuery] string session, [FromQuery] int slotIndex)
    {
        if (session != "SANG" && session != "CHIEU") return BadRequest(new { message = "session phải là SANG hoặc CHIEU" });
        await _service.DeleteRowAsync(MonthKeyHelper.Normalize(monthKey), session, slotIndex);
        return Ok(new { success = true });
    }

    [HttpPost("sync-from-weekly")]
    public async Task<IActionResult> SyncFromWeekly([FromBody] SyncWeeklyToMonthlyRequest request)
    {
        var result = await _service.SyncWeeklyToMonthlyAsync(request);
        return Ok(new
        {
            success = true,
            insertedCount = result.InsertedCount,
            updatedCount = result.UpdatedCount,
            removedCount = result.RemovedCount
        });
    }

    [HttpPost("duplicate-week")]
    public async Task<IActionResult> DuplicateWeek([FromBody] DuplicateWeekRequest request)
    {
        int insertedCount = await _service.DuplicateWeekAsync(request);
        return Ok(new { success = true, insertedCount });
    }

    [HttpGet("summary")]
    public async Task<ActionResult<MonthlySummaryResponse>> GetSummary([FromQuery] string? monthKey, [FromQuery] int? week)
    {
        monthKey = MonthKeyHelper.Normalize(monthKey);

        var summary = await _service.CalculateSummaryAsync(monthKey, week);
        return Ok(summary);
    }
}
