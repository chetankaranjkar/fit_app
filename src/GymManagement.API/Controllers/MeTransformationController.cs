using GymManagement.Core.DTOs;
using GymManagement.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymManagement.API.Controllers;

[ApiController]
[Route("api/me")]
[Authorize]
public sealed class MeTransformationController : ControllerBase
{
    private readonly IMemberSelfReportService _selfReports;
    private readonly ITrainerMemberAssessmentService _assessments;

    public MeTransformationController(
        IMemberSelfReportService selfReports,
        ITrainerMemberAssessmentService assessments)
    {
        _selfReports = selfReports;
        _assessments = assessments;
    }

    [HttpGet("self-reports")]
    public async Task<ActionResult<IReadOnlyList<MemberSelfReportDto>>> ListSelfReports(
        [FromQuery] int? utcOffsetMinutes,
        CancellationToken ct)
    {
        var userId = ResolveUserId();
        if (userId == null)
            return Unauthorized();
        await _selfReports.RememberOffsetAsync(userId.Value, utcOffsetMinutes, ct);
        return Ok(await _selfReports.ListMineAsync(userId.Value, ct));
    }

    [HttpPost("self-reports")]
    public async Task<ActionResult<MemberSelfReportDto>> CreateSelfReport(
        [FromBody] SaveMemberSelfReportDto dto,
        CancellationToken ct)
    {
        var userId = ResolveUserId();
        if (userId == null)
            return Unauthorized();
        try
        {
            return Ok(await _selfReports.CreateMineAsync(userId.Value, dto ?? new SaveMemberSelfReportDto(), ct));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("assessments")]
    public async Task<ActionResult<IReadOnlyList<TrainerMemberAssessmentDto>>> ListAssessments(CancellationToken ct)
    {
        var userId = ResolveUserId();
        if (userId == null)
            return Unauthorized();
        return Ok(await _assessments.ListForMemberAsync(userId.Value, ct));
    }

    private int? ResolveUserId()
    {
        if (HttpContext.Items.TryGetValue("JwtProfileUserId", out var item) && item is int profileId && profileId > 0)
            return profileId;
        var profile = User.FindFirst("userId")?.Value ?? User.FindFirst("uid")?.Value;
        return int.TryParse(profile, out var id) && id > 0 ? id : null;
    }
}
