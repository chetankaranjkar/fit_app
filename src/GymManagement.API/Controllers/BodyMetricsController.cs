using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GymManagement.API.Attributes;
using GymManagement.Core.Authorization;
using GymManagement.Core.DTOs;
using GymManagement.Core.Services;
using GymManagement.API.Extensions;

namespace GymManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [HasAnyPermission(PermissionCodes.UsersAccess, PermissionCodes.TrainerAccess)]
    public class BodyMetricsController : ControllerBase
    {
        private readonly IBodyMetricsService _bodyMetricsService;
        private readonly IMemberSensitiveAccessService _access;
        private readonly IProgressPhotoUrlSigner _signer;

        public BodyMetricsController(
            IBodyMetricsService bodyMetricsService,
            IMemberSensitiveAccessService access,
            IProgressPhotoUrlSigner signer)
        {
            _bodyMetricsService = bodyMetricsService;
            _access = access;
            _signer = signer;
        }

        /// <summary>Get body metrics history for a user. Latest snapshot is in UserDetails (GET /api/Users/{id}/details).</summary>
        [HttpGet("user/{userId}/logs")]
        public async Task<ActionResult<IEnumerable<BodyMetricsLogDto>>> GetBodyMetricsLogsByUser(
            int userId,
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to,
            [FromQuery] int? take,
            CancellationToken cancellationToken)
        {
            if (!await _access.CanAccessMemberAsync(userId, cancellationToken))
                return Forbid();
            var logs = (await _bodyMetricsService.GetBodyMetricsLogsByUserIdAsync(userId, from, to, take)).ToList();
            RewritePhotoUrls(logs);
            return Ok(logs);
        }

        [HttpGet("user/{userId}/logs/page")]
        public async Task<ActionResult<BodyMetricsLogPageDto>> GetBodyMetricsLogsPage(
            int userId,
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            if (!await _access.CanAccessMemberAsync(userId, cancellationToken))
                return Forbid();
            var result = await _bodyMetricsService.GetBodyMetricsLogsPageAsync(userId, from, to, page, pageSize);
            RewritePhotoUrls(result.Items);
            return Ok(result);
        }

        [HttpGet("user/{userId}/latest")]
        /// <summary>Get the most recent body metrics reading for a user.</summary>
        /// <remarks>
        /// Snapshot endpoint: returns a single latest log entry ordered by measurement date (then created date).
        /// Use this when UI needs one "latest" record instead of full history.
        /// </remarks>
        [ProducesResponseType(typeof(BodyMetricsLogDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<BodyMetricsLogDto>> GetLatestBodyMetricsByUser(int userId, CancellationToken cancellationToken)
        {
            if (!await _access.CanAccessMemberAsync(userId, cancellationToken))
                return Forbid();
            var latest = await _bodyMetricsService.GetLatestBodyMetricsByUserIdAsync(userId);
            if (latest == null)
                return NotFound();
            RewritePhotoUrls(new[] { latest });
            return Ok(latest);
        }

        [HttpGet("user/{userId}/current")]
        /// <summary>Get the current body metrics snapshot for a user.</summary>
        /// <remarks>
        /// Currently equivalent to <c>latest</c> and returns one reading representing the user's current state.
        /// This endpoint exists to keep "current snapshot" semantics explicit for clients.
        /// </remarks>
        [ProducesResponseType(typeof(BodyMetricsLogDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<BodyMetricsLogDto>> GetCurrentBodyMetricsByUser(int userId, CancellationToken cancellationToken)
        {
            if (!await _access.CanAccessMemberAsync(userId, cancellationToken))
                return Forbid();
            var current = await _bodyMetricsService.GetCurrentBodyMetricsByUserIdAsync(userId);
            if (current == null)
                return NotFound();
            RewritePhotoUrls(new[] { current });
            return Ok(current);
        }

        [HttpPost("logs")]
        public async Task<ActionResult<BodyMetricsLogDto>> CreateBodyMetricsLog(CreateBodyMetricsLogDto dto, CancellationToken cancellationToken)
        {
            if (!await _access.CanAccessMemberAsync(dto.UserId, cancellationToken))
                return Forbid();
            var log = await _bodyMetricsService.CreateBodyMetricsLogAsync(dto, HttpContext.GetJwtProfileUserId());
            RewritePhotoUrls(new[] { log });
            return CreatedAtAction(nameof(GetBodyMetricsLogsByUser), new { userId = dto.UserId }, log);
        }

        [HttpPut("logs/{id}")]
        public async Task<ActionResult<BodyMetricsLogDto>> UpdateBodyMetricsLog(int id, UpdateBodyMetricsLogDto dto, CancellationToken cancellationToken)
        {
            if (!await _access.CanAccessBodyMetricsLogAsync(id, cancellationToken))
                return Forbid();

            var changedByUser = HttpContext.GetJwtProfileUserId()?.ToString()
                ?? HttpContext.GetJwtAuthUserId()?.ToString()
                ?? User?.Identity?.Name
                ?? "system";

            var updated = await _bodyMetricsService.UpdateBodyMetricsLogAsync(id, dto, changedByUser);
            if (updated == null)
                return NotFound();
            RewritePhotoUrls(new[] { updated });
            return Ok(updated);
        }

        [HttpDelete("logs/{id}")]
        public async Task<IActionResult> DeleteBodyMetricsLog(int id, CancellationToken cancellationToken)
        {
            if (!await _access.CanAccessBodyMetricsLogAsync(id, cancellationToken))
                return Forbid();

            var changedByUser = HttpContext.GetJwtProfileUserId()?.ToString()
                ?? HttpContext.GetJwtAuthUserId()?.ToString()
                ?? "system";

            var deleted = await _bodyMetricsService.DeleteBodyMetricsLogAsync(id, changedByUser);
            if (!deleted)
                return NotFound();
            return NoContent();
        }

        private void RewritePhotoUrls(IEnumerable<BodyMetricsLogDto> logs)
        {
            foreach (var log in logs)
                log.ProgressPictureUrl = _signer.RewriteIfSensitive(log.ProgressPictureUrl, photoId: null);
        }
    }
}
