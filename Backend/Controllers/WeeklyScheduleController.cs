using CoachTracker.DTOs.Requests;
using CoachTracker.Models;
using CoachTracker.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CoachTracker.Controllers;

[ApiController]
[Route("api/weekly-schedule")]
public class WeeklyScheduleController : ControllerBase
{
    private readonly IWeeklyScheduleService _weeklyService;

    public WeeklyScheduleController(IWeeklyScheduleService weeklyService)
    {
        _weeklyService = weeklyService;
    }

    [HttpGet]
    public async Task<ActionResult<List<WeeklySlot>>> GetAll()
    {
        return Ok(await _weeklyService.GetAllAsync());
    }

    [HttpPut("cell")]
    public async Task<IActionResult> UpsertCell([FromBody] UpsertWeeklyCellRequest request)
    {
        await _weeklyService.UpsertCellAsync(request);
        return Ok(new { success = true });
    }

    [HttpDelete("row")]
    public async Task<IActionResult> DeleteRow([FromQuery] string session, [FromQuery] int slotIndex)
    {
        if (session != "SANG" && session != "CHIEU") return BadRequest(new { message = "session phải là SANG hoặc CHIEU" });
        await _weeklyService.DeleteRowAsync(session, slotIndex);
        return Ok(new { success = true });
    }
}
