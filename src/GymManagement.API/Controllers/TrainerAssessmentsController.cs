using GymManagement.API.Attributes;
using GymManagement.Core.Authorization;
using GymManagement.Core.DTOs;
using GymManagement.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymManagement.API.Controllers;

[ApiController]
[Route("api/workout/users/{userId:int}/assessments")]
[Authorize]
public sealed class TrainerAssessmentsController : ControllerBase
{
    private readonly ITrainerMemberAssessmentService _assessments;
    private readonly IMemberSensitiveAccessService _access;

    public TrainerAssessmentsController(
        ITrainerMemberAssessmentService assessments,
        IMemberSensitiveAccessService access)
    {
        _assessments = assessments;
        _access = access;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TrainerMemberAssessmentDto>>> List(int userId, CancellationToken ct)
    {
        try
        {
            return Ok(await _assessments.ListForMemberAsync(userId, ct));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPost]
    [HasPermission(PermissionCodes.TrainerAccess)]
    public async Task<ActionResult<TrainerMemberAssessmentDto>> Create(
        int userId,
        [FromBody] SaveTrainerMemberAssessmentDto dto,
        CancellationToken ct)
    {
        var trainerUserId = ResolveUserId();
        if (trainerUserId == null)
            return Unauthorized();

        try
        {
            await _access.EnsureCanAccessMemberAsync(userId, ct);
            return Ok(await _assessments.CreateAsync(userId, trainerUserId.Value, dto ?? new SaveTrainerMemberAssessmentDto(), ct));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private int? ResolveUserId()
    {
        if (HttpContext.Items.TryGetValue("JwtProfileUserId", out var item) && item is int profileId && profileId > 0)
            return profileId;
        var profile = User.FindFirst("userId")?.Value ?? User.FindFirst("uid")?.Value;
        return int.TryParse(profile, out var id) && id > 0 ? id : null;
    }
}
