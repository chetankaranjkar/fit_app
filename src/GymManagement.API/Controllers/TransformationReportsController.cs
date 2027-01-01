using GymManagement.API.Attributes;
using GymManagement.Core.Authorization;
using GymManagement.Core.DTOs;
using GymManagement.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymManagement.API.Controllers;

[ApiController]
[Authorize]
public sealed class TransformationReportsController : ControllerBase
{
    private readonly ITransformationReportService _reports;
    private readonly ITransformationAnalyticsService _analytics;
    private readonly IMemberSensitiveAccessService _access;

    public TransformationReportsController(
        ITransformationReportService reports,
        ITransformationAnalyticsService analytics,
        IMemberSensitiveAccessService access)
    {
        _reports = reports;
        _analytics = analytics;
        _access = access;
    }

    [HttpGet("api/me/transformation-report")]
    public async Task<IActionResult> MyReport(
        [FromQuery] bool includePhotos = false,
        [FromQuery] int utcOffsetMinutes = 0,
        CancellationToken ct = default)
    {
        var userId = ResolveUserId();
        if (userId == null)
            return Unauthorized();
        var bytes = await _reports.GeneratePdfAsync(userId.Value, includePhotos, utcOffsetMinutes, ct);
        return File(bytes, "application/pdf", $"transformation-report-{userId}.pdf");
    }

    [HttpGet("api/workout/users/{userId:int}/transformation-report")]
    public async Task<IActionResult> MemberReport(
        int userId,
        [FromQuery] bool includePhotos = false,
        [FromQuery] int utcOffsetMinutes = 0,
        CancellationToken ct = default)
    {
        try
        {
            await _access.EnsureCanAccessMemberAsync(userId, ct);
            var bytes = await _reports.GeneratePdfAsync(userId, includePhotos, utcOffsetMinutes, ct);
            return File(bytes, "application/pdf", $"transformation-report-{userId}.pdf");
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpGet("api/reports/transformation-analytics")]
    [HasPermission(PermissionCodes.Reports)]
    public async Task<ActionResult<TransformationAnalyticsDto>> Analytics(
        [FromQuery] int utcOffsetMinutes = 0,
        CancellationToken ct = default)
    {
        return Ok(await _analytics.GetAsync(utcOffsetMinutes, ct));
    }

    private int? ResolveUserId()
    {
        if (HttpContext.Items.TryGetValue("JwtProfileUserId", out var item) && item is int profileId && profileId > 0)
            return profileId;
        var profile = User.FindFirst("userId")?.Value ?? User.FindFirst("uid")?.Value;
        return int.TryParse(profile, out var id) && id > 0 ? id : null;
    }
}
