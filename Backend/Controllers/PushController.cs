using CoachTracker.Auth;
using CoachTracker.DTOs.Requests;
using CoachTracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoachTracker.Controllers;

[ApiController]
[Route("api/push")]
public class PushController : ControllerBase
{
    private readonly PushService _push;
    private readonly ICurrentUser _user;

    public PushController(PushService push, ICurrentUser user)
    {
        _push = push;
        _user = user;
    }

    // Khóa công khai để trình duyệt đăng ký nhận thông báo
    [AllowAnonymous]
    [HttpGet("public-key")]
    public async Task<IActionResult> PublicKey()
    {
        var vapid = await _push.GetVapidAsync();
        return Ok(new { publicKey = vapid.PublicKey });
    }

    [HttpGet("status")]
    public async Task<IActionResult> Status()
    {
        var settings = await _push.GetSettingsAsync(_user.Id);
        return Ok(new
        {
            devices = await _push.CountDevicesAsync(_user.Id),
            settings = new { settings.Morning, settings.BeforeShift, settings.BeforeMinutes }
        });
    }

    [HttpPost("subscribe")]
    public async Task<IActionResult> Subscribe([FromBody] PushSubscribeRequest request)
    {
        await _push.SubscribeAsync(_user.Id, request);
        return Ok(new { success = true });
    }

    [HttpPost("unsubscribe")]
    public async Task<IActionResult> Unsubscribe([FromBody] PushUnsubscribeRequest request)
    {
        await _push.UnsubscribeAsync(_user.Id, request.Endpoint);
        return Ok(new { success = true });
    }

    [HttpPut("settings")]
    public async Task<IActionResult> SaveSettings([FromBody] PushSettingsRequest request)
    {
        var s = await _push.SaveSettingsAsync(_user.Id, request);
        return Ok(new { s.Morning, s.BeforeShift, s.BeforeMinutes });
    }

    [HttpPost("test")]
    public async Task<IActionResult> Test()
    {
        var count = await _push.SendTestAsync(_user.Id);
        if (count == 0) return BadRequest(new { message = "Chưa có thiết bị nào nhận được. Hãy bấm \"Bật thông báo\" trên điện thoại trước." });
        return Ok(new { sent = count });
    }

    // Gọi định kỳ từ dịch vụ hẹn giờ bên ngoài (VD cron-job.org mỗi 10 phút)
    // để server Render không ngủ và gửi thông báo đúng giờ. Gọi nhiều lần cũng không gửi trùng.
    [AllowAnonymous]
    [HttpGet("tick")]
    public async Task<IActionResult> Tick()
    {
        var sent = await _push.RunDueAsync(HttpContext.RequestAborted);
        return Ok(new { ok = true, sent, time = Helpers.VnTime.Now.ToString("yyyy-MM-dd HH:mm") });
    }
}
