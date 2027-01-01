using GymManagement.API.Attributes;
using GymManagement.API.Middleware;
using GymManagement.API.Services;
using GymManagement.Core.Authorization;
using GymManagement.Core.DTOs;
using GymManagement.Core.DTOs.WorkoutTracking;
using GymManagement.Core.Exceptions;
using GymManagement.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymManagement.API.Controllers;

/// <summary>
/// Live workout tracking (Strong/Hevy-style). Plan templates remain on <c>WorkoutPlans</c>;
/// performed sets are stored in <c>WorkoutSessionExercises</c>.
/// </summary>
[ApiController]
[Route("api/workout")]
[Authorize]
public sealed class WorkoutTrackingController : ControllerBase
{
    private readonly IWorkoutTrackingService _tracking;
    private readonly IMemberCycleProgressService _cycleProgress;
    private readonly IMemberWorkoutCheckpointService _checkpoints;

    public WorkoutTrackingController(
        IWorkoutTrackingService tracking,
        IMemberCycleProgressService cycleProgress,
        IMemberWorkoutCheckpointService checkpoints)
    {
        _tracking = tracking;
        _cycleProgress = cycleProgress;
        _checkpoints = checkpoints;
    }

    [HttpPost("start")]
    [ProducesResponseType(typeof(ActiveWorkoutSessionDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ActiveWorkoutSessionDto>> Start(
        [FromBody] StartWorkoutRequestDto dto,
        CancellationToken ct)
    {
        try
        {
            return Ok(await _tracking.StartAsync(dto, ResolveUserId(), ct));
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ConflictException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
    }

    [HttpGet("today/{memberId:int}")]
    [ProducesResponseType(typeof(TodayWorkoutStateDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TodayWorkoutStateDto>> GetToday(
        int memberId,
        [FromQuery] int? workoutPlanId,
        [FromQuery] int? utcOffsetMinutes,
        CancellationToken ct)
    {
        try
        {
            return Ok(await _tracking.GetTodayAsync(memberId, workoutPlanId, utcOffsetMinutes, ResolveUserId(), ct));
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpGet("active/{memberId:int}")]
    [ProducesResponseType(typeof(ActiveWorkoutActiveResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ActiveWorkoutActiveResponseDto>> GetActive(int memberId, CancellationToken ct)
    {
        try
        {
            var active = await _tracking.GetActiveAsync(memberId, ResolveUserId(), ct);
            return active == null ? NotFound(new { message = "No active workout." }) : Ok(active);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPost("log-set")]
    [ProducesResponseType(typeof(WorkoutSessionExerciseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkoutSessionExerciseDto>> LogSet(
        [FromBody] LogWorkoutSetRequestDto dto,
        CancellationToken ct)
    {
        try
        {
            return Ok(await _tracking.LogSetAsync(dto, ResolveUserId(), ct));
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ConflictException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPost("complete/{sessionId:int}")]
    [ProducesResponseType(typeof(ActiveWorkoutSessionDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ActiveWorkoutSessionDto>> Complete(
        int sessionId,
        [FromQuery] decimal? caloriesBurned,
        CancellationToken ct)
    {
        try
        {
            return Ok(await _tracking.CompleteAsync(sessionId, ResolveUserId(), caloriesBurned, ct));
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ConflictException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpGet("exercise-history/{memberId:int}/{exerciseId:int}")]
    [ProducesResponseType(typeof(WorkoutExerciseHistoryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkoutExerciseHistoryDto>> ExerciseHistory(
        int memberId,
        int exerciseId,
        [FromQuery] int take = 50,
        CancellationToken ct = default)
    {
        try
        {
            return Ok(await _tracking.GetExerciseHistoryAsync(memberId, exerciseId, ResolveUserId(), take, ct));
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpGet("dashboard/{memberId:int}")]
    [ProducesResponseType(typeof(WorkoutDashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkoutDashboardDto>> Dashboard(int memberId, CancellationToken ct)
    {
        try
        {
            return Ok(await _tracking.GetDashboardAsync(memberId, ResolveUserId(), ct));
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>Resolve <see cref="Member"/> id for the logged-in user (member app).</summary>
    [HttpGet("my-member-id")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<ActionResult> MyMemberId(CancellationToken ct)
    {
        var userId = ResolveUserId();
        if (!userId.HasValue) return Unauthorized();
        var memberId = await _tracking.ResolveMemberIdForUserAsync(userId.Value, ct);
        return memberId == null ? NotFound(new { message = "Member profile not found." }) : Ok(new { memberId });
    }

    [HttpGet("trainer/members/{memberId:int}/timeline")]
    [ProducesResponseType(typeof(MemberWorkoutTimelineDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<MemberWorkoutTimelineDto>> TrainerMemberTimeline(
        int memberId,
        [FromQuery] int take = 40,
        CancellationToken ct = default)
    {
        var userId = ResolveUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            return Ok(await _tracking.GetMemberTimelineForTrainerAsync(userId.Value, memberId, take, ct));
        }
        catch (NotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("session/{sessionId:int}/detail")]
    [ProducesResponseType(typeof(WorkoutSessionDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkoutSessionDetailDto>> SessionDetail(int sessionId, CancellationToken ct)
    {
        try
        {
            return Ok(await _tracking.GetSessionDetailAsync(
                sessionId,
                ResolveUserId(),
                UserDirectoryScope.HasUsersAccess(HttpContext),
                ct));
        }
        catch (NotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    /// <summary>
    /// Paged synced workout history for a profile user id (<c>Users.Id</c>).
    /// Does not widen <c>GET trainer/members</c>.
    /// </summary>
    [HttpGet("users/{userId:int}/history")]
    [ProducesResponseType(typeof(MemberWorkoutHistoryPageDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<MemberWorkoutHistoryPageDto>> MemberHistory(
        int userId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] int utcOffsetMinutes = 0,
        [FromQuery] string? status = null,
        CancellationToken ct = default)
    {
        try
        {
            return Ok(await _tracking.GetMemberWorkoutHistoryAsync(
                userId,
                new MemberWorkoutHistoryQueryDto
                {
                    Page = page,
                    PageSize = pageSize,
                    From = from,
                    To = to,
                    UtcOffsetMinutes = utcOffsetMinutes,
                    Status = status,
                },
                ResolveUserId(),
                UserDirectoryScope.HasUsersAccess(HttpContext),
                ct));
        }
        catch (NotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    /// <summary>
    /// Compares recorded attendance, workouts, exercises, and measurements across workout cycles.
    /// Access matches workout history: the member, UsersAccess, or an active coach assignment.
    /// </summary>
    [HttpGet("users/{userId:int}/cycle-progress")]
    [ProducesResponseType(typeof(MemberCycleProgressReportDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<MemberCycleProgressReportDto>> CycleProgress(
        int userId,
        [FromQuery] int utcOffsetMinutes = 0,
        CancellationToken ct = default)
    {
        try
        {
            return Ok(await _cycleProgress.GetForUserAsync(
                userId,
                utcOffsetMinutes,
                ResolveUserId(),
                UserDirectoryScope.HasUsersAccess(HttpContext),
                ct));
        }
        catch (NotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost("users/{userId:int}/checkpoints/{id:int}/complete")]
    public async Task<ActionResult<MemberWorkoutCheckpointDto>> CompleteCheckpoint(
        int userId,
        int id,
        [FromBody] CompleteMemberCheckpointDto dto,
        CancellationToken ct = default)
    {
        try
        {
            await _cycleProgress.GetForUserAsync(userId, 0, ResolveUserId(), UserDirectoryScope.HasUsersAccess(HttpContext), ct);
            return Ok(await _checkpoints.CompleteAsync(userId, id, dto ?? new CompleteMemberCheckpointDto(), ct));
        }
        catch (NotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPost("users/{userId:int}/checkpoints/{id:int}/skip")]
    public async Task<ActionResult<MemberWorkoutCheckpointDto>> SkipCheckpoint(
        int userId,
        int id,
        [FromBody] SkipMemberCheckpointDto dto,
        CancellationToken ct = default)
    {
        try
        {
            await _cycleProgress.GetForUserAsync(userId, 0, ResolveUserId(), UserDirectoryScope.HasUsersAccess(HttpContext), ct);
            return Ok(await _checkpoints.SkipAsync(userId, id, dto ?? new SkipMemberCheckpointDto(), ct));
        }
        catch (NotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpGet("admin/monitoring")]
    [HasPermissionOrAdmin(PermissionCodes.UsersAccess)]
    [ProducesResponseType(typeof(WorkoutAdminMonitoringDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkoutAdminMonitoringDto>> AdminMonitoring(
        [FromQuery] int take = 50,
        CancellationToken ct = default)
    {
        try
        {
            return Ok(await _tracking.GetAdminMonitoringAsync(take, ct));
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    /// <summary>Trainer view: recent workouts for assigned members.</summary>
    [HttpGet("trainer/members")]
    [ProducesResponseType(typeof(IReadOnlyList<MemberWorkoutSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MemberWorkoutSummaryDto>>> TrainerMemberWorkouts(
        [FromQuery] int take = 30,
        CancellationToken ct = default)
    {
        var userId = ResolveUserId();
        if (!userId.HasValue) return Unauthorized();
        return Ok(await _tracking.GetMemberSummariesForTrainerAsync(userId.Value, take, ct));
    }

    private int? ResolveUserId()
    {
        var v = HttpContext.Items[JwtUserContextMiddleware.ProfileUserIdKey]?.ToString();
        return int.TryParse(v, out var id) ? id : null;
    }
}
