using CoachTracker.DTOs.Requests;
using CoachTracker.DTOs.Responses;
using CoachTracker.Helpers;
using CoachTracker.Models;
using CoachTracker.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CoachTracker.Controllers;

[ApiController]
[Route("api/payroll")]
public class PayrollController : ControllerBase
{
    private readonly IPayrollService _payrollService;

    public PayrollController(IPayrollService payrollService)
    {
        _payrollService = payrollService;
    }

    // Bảng chốt công + tiền đã nhận của 1 tháng
    [HttpGet]
    public async Task<ActionResult<PayrollMonthResponse>> GetMonth([FromQuery] string? monthKey)
    {
        return Ok(await _payrollService.GetMonthAsync(MonthKeyHelper.Normalize(monthKey)));
    }

    // Các tháng trước còn tiền chưa nhận (để nhắc)
    [HttpGet("outstanding")]
    public async Task<ActionResult<OutstandingResponse>> GetOutstanding()
    {
        return Ok(await _payrollService.GetOutstandingAsync());
    }

    [HttpPost("payments")]
    public async Task<ActionResult<Payment>> AddPayment([FromBody] PaymentRequest request)
    {
        return Ok(await _payrollService.AddPaymentAsync(request));
    }

    [HttpPut("payments/{id}")]
    public async Task<IActionResult> UpdatePayment(string id, [FromBody] PaymentRequest request)
    {
        var ok = await _payrollService.UpdatePaymentAsync(id, request);
        if (!ok) return NotFound(new { message = "Không tìm thấy khoản tiền này" });
        return Ok(new { success = true });
    }

    [HttpDelete("payments/{id}")]
    public async Task<IActionResult> DeletePayment(string id)
    {
        var ok = await _payrollService.DeletePaymentAsync(id);
        if (!ok) return NotFound(new { message = "Không tìm thấy khoản tiền này" });
        return NoContent();
    }

    // ---- Chốt công từng Job ----
    [HttpPost("jobs/close")]
    public async Task<ActionResult<JobClosing>> CloseJob([FromBody] CloseJobRequest request)
    {
        return Ok(await _payrollService.CloseJobAsync(request));
    }

    [HttpPost("jobs/close-all")]
    public async Task<IActionResult> CloseAllJobs([FromBody] CloseMonthRequest request)
    {
        var count = await _payrollService.CloseAllJobsAsync(request.MonthKey);
        return Ok(new { success = true, closedCount = count });
    }

    [HttpDelete("closings/{id}")]
    public async Task<IActionResult> ReopenJob(string id)
    {
        var ok = await _payrollService.ReopenJobAsync(id);
        if (!ok) return NotFound(new { message = "Không tìm thấy lần chốt công này" });
        return NoContent();
    }

    [HttpPost("closings/{id}/pay")]
    public async Task<ActionResult<Payment>> ConfirmPayment(string id, [FromBody] ConfirmPaymentRequest request)
    {
        return Ok(await _payrollService.ConfirmPaymentAsync(id, request));
    }

    // ---- Khóa cả tháng (cách cũ, vẫn giữ để mở khóa tháng đã khóa trước đây) ----
    [HttpPost("close")]
    public async Task<ActionResult<PayrollMonthResponse>> CloseMonth([FromBody] CloseMonthRequest request)
    {
        return Ok(await _payrollService.CloseMonthAsync(request.MonthKey));
    }

    [HttpPost("reopen")]
    public async Task<IActionResult> ReopenMonth([FromBody] CloseMonthRequest request)
    {
        await _payrollService.ReopenMonthAsync(request.MonthKey);
        return Ok(new { success = true });
    }
}
