using CoachTracker.Models;
using CoachTracker.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CoachTracker.Controllers;

[ApiController]
[Route("api/[controller]")]
public class JobsController : ControllerBase
{
    private readonly IJobService _jobService;

    public JobsController(IJobService jobService)
    {
        _jobService = jobService;
    }

    [HttpGet]
    public async Task<ActionResult<List<Job>>> GetAll()
    {
        return Ok(await _jobService.GetAllAsync());
    }

    [HttpPost]
    public async Task<ActionResult<Job>> Create([FromBody] Job job)
    {
        var created = await _jobService.CreateAsync(job);
        return Ok(created);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] Job job)
    {
        var ok = await _jobService.UpdateAsync(id, job);
        if (!ok) return NotFound();
        return Ok(job);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var ok = await _jobService.DeleteAsync(id);
        if (!ok) return NotFound();
        return NoContent();
    }
}
