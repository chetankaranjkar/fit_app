using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GymManagement.Core.DTOs;
using GymManagement.Core.Exceptions;
using GymManagement.Core.Services;
using GymManagement.Core.Support;
using GymManagement.Core.Validation;
using Microsoft.Extensions.Configuration;
using GymManagement.Domain.Entities;
using GymManagement.Infrastructure.Data;
using GymManagement.Infrastructure.Services;
using GymManagement.API.Services;
using GymManagement.API.Extensions;

namespace GymManagement.API.Controllers
{
    /// <summary>
    /// Self-service endpoints for the authenticated member's mobile app.
    /// All actions read the user from the JWT (no permission checks beyond <see cref="AuthorizeAttribute"/>).
    /// </summary>
    [ApiController]
    [Route("api/me")]
    [Authorize]
    public class MeController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly IMembershipPaymentService _membershipPaymentService;
        private readonly IOnlinePaymentService _onlinePaymentService;
        private readonly IMobileNumberAvailabilityService _mobileAvailability;
        private readonly IBodyMetricsService _bodyMetricsService;
        private readonly WebRootImageStorage _imageStorage;
        private readonly WorkoutPlanScheduleResolver _scheduleResolver;
        private readonly IMemberCycleProgressService _cycleProgress;
        private readonly IMemberWorkoutCheckpointService _checkpoints;
        private readonly IConfiguration _configuration;

        public MeController(
            ApplicationDbContext db,
            IMembershipPaymentService membershipPaymentService,
            IOnlinePaymentService onlinePaymentService,
            IMobileNumberAvailabilityService mobileAvailability,
            IBodyMetricsService bodyMetricsService,
            WebRootImageStorage imageStorage,
            WorkoutPlanScheduleResolver scheduleResolver,
            IMemberCycleProgressService cycleProgress,
            IMemberWorkoutCheckpointService checkpoints,
            IConfiguration configuration)
        {
            _db = db;
            _membershipPaymentService = membershipPaymentService;
            _onlinePaymentService = onlinePaymentService;
            _mobileAvailability = mobileAvailability;
            _bodyMetricsService = bodyMetricsService;
            _imageStorage = imageStorage;
            _cycleProgress = cycleProgress;
            _checkpoints = checkpoints;
            _scheduleResolver = scheduleResolver;
            _configuration = configuration;
        }

        /// <summary>Payment gate info for mobile / member apps (allowed while access is otherwise blocked).</summary>
        [HttpGet("membership-billing/access")]
        public async Task<ActionResult<MemberBillingAccessDto>> GetMembershipBillingAccess()
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();
            return Ok(await _membershipPaymentService.GetMemberBillingAccessAsync(userId.Value));
        }

        /// <summary>Create a Razorpay order for the member's pending membership balance.</summary>
        [HttpPost("payments/razorpay/order")]
        public async Task<ActionResult<RazorpayOrderResponseDto>> CreateRazorpayOrder(
            [FromBody] CreateRazorpayOrderRequestDto? request,
            CancellationToken cancellationToken)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            try
            {
                var order = await _onlinePaymentService
                    .CreateRazorpayOrderAsync(userId.Value, request ?? new CreateRazorpayOrderRequestDto(), cancellationToken)
                    .ConfigureAwait(false);
                return Ok(order);
            }
            catch (KeyNotFoundException ex)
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
        }

        /// <summary>Outstanding balance to settle online vs renewal at reception, plus the latest checkout attempt.</summary>
        [HttpGet("payments/razorpay/summary")]
        public async Task<ActionResult<MemberOnlinePaymentSummaryDto>> GetOnlinePaymentSummary(
            CancellationToken cancellationToken)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();
            return Ok(await _onlinePaymentService
                .GetMemberOnlinePaymentSummaryAsync(userId.Value, cancellationToken)
                .ConfigureAwait(false));
        }

        /// <summary>Attempt status; re-checks Razorpay when the attempt is not final (reload, lost verify response).</summary>
        [HttpGet("payments/razorpay/orders/{orderId}")]
        public async Task<ActionResult<OnlinePaymentAttemptDto>> GetRazorpayOrderStatus(
            string orderId,
            CancellationToken cancellationToken)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();
            try
            {
                return Ok(await _onlinePaymentService
                    .GetRazorpayOrderStatusAsync(userId.Value, orderId, cancellationToken)
                    .ConfigureAwait(false));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        /// <summary>Checkout dismissed by the member; billing is not touched.</summary>
        [HttpPost("payments/razorpay/orders/{orderId}/cancel")]
        public async Task<ActionResult<OnlinePaymentAttemptDto>> CancelRazorpayOrder(
            string orderId,
            CancellationToken cancellationToken)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();
            try
            {
                return Ok(await _onlinePaymentService
                    .CancelRazorpayOrderAsync(userId.Value, orderId, cancellationToken)
                    .ConfigureAwait(false));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        /// <summary>Verify Razorpay checkout and record membership payment.</summary>
        [HttpPost("payments/razorpay/verify")]
        public async Task<ActionResult<RazorpayVerifyResponseDto>> VerifyRazorpayPayment(
            [FromBody] RazorpayVerifyRequestDto? request,
            CancellationToken cancellationToken)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();
            if (request == null)
                return BadRequest(new { message = "Request body is required." });

            try
            {
                var result = await _onlinePaymentService
                    .VerifyRazorpayPaymentAsync(userId.Value, request, cancellationToken)
                    .ConfigureAwait(false);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                // 400, not 401: a bad gateway signature must not trigger the client's session-expiry handling.
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>Membership billing history and receipts for the authenticated member.</summary>
        [HttpGet("invoices")]
        public async Task<ActionResult<IReadOnlyList<MeInvoiceSummaryDto>>> GetInvoices()
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            var payments = await _membershipPaymentService.GetByUserIdAsync(userId.Value).ConfigureAwait(false);
            return Ok(payments.Select(MapMeInvoice).ToList());
        }

        /// <summary>Download invoice PDF for the member's own membership payment.</summary>
        [HttpGet("invoices/{membershipPaymentId:int}/pdf")]
        public async Task<IActionResult> GetInvoicePdf(int membershipPaymentId)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            var owned = await _db.MembershipPayments.AsNoTracking()
                .AnyAsync(p => p.Id == membershipPaymentId && p.UserId == userId.Value && !p.IsDeleted)
                .ConfigureAwait(false);
            if (!owned)
                return NotFound();

            var bytes = await _membershipPaymentService
                .GetInvoicePdfForMembershipPaymentAsync(membershipPaymentId)
                .ConfigureAwait(false);
            if (bytes == null || bytes.Length == 0)
                return NotFound(new { message = "Invoice PDF is not available yet." });

            return File(bytes, "application/pdf", $"membership-invoice-{membershipPaymentId}.pdf");
        }

        /// <summary>Register or refresh Firebase Cloud Messaging token for this device.</summary>
        [HttpPost("push-token")]
        public async Task<IActionResult> RegisterPushToken([FromBody] RegisterMePushTokenDto? dto)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();
            if (dto == null)
                return BadRequest(new { message = "Request body is required." });

            var token = (dto.Token ?? string.Empty).Trim();
            var deviceId = (dto.DeviceUniqueId ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(deviceId))
                return BadRequest(new { message = "Token and deviceUniqueId are required." });

            var device = await _db.UserDevices
                .FirstOrDefaultAsync(d =>
                    d.UserId == userId.Value
                    && d.DeviceUniqueId == deviceId
                    && !d.IsDeleted)
                .ConfigureAwait(false);
            if (device == null)
                return NotFound(new { message = "Device not registered. Sign in again from this device." });

            device.FcmToken = token;
            device.FcmTokenUpdatedAt = DateTime.UtcNow;
            device.UpdatedDate = DateTime.UtcNow;
            await _db.SaveChangesAsync().ConfigureAwait(false);
            return Ok(new { message = "Push token registered." });
        }

        /// <summary>Aggregate dashboard for the home screen of the mobile app.</summary>
        [HttpGet("dashboard")]
        public async Task<ActionResult<MeDashboardDto>> GetDashboard()
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value);
            if (user == null) return NotFound();

            var auth = await _db.AuthUsers.AsNoTracking().FirstOrDefaultAsync(a => a.UserId == userId.Value);

            var profile = await BuildProfileDtoAsync(user, auth?.Email);

            var membership = await GetActiveMembershipAsync(userId.Value);
            var attendance = await BuildAttendanceSummaryAsync(userId.Value);
            var latestMetric = await GetLatestBodyMetricAsync(userId.Value);
            var schedule = await GetUpcomingScheduleAsync(userId.Value);
            var notifications = await GetRecentNotificationsAsync(userId.Value);

            return Ok(new MeDashboardDto
            {
                Profile = profile,
                Membership = membership,
                Attendance = attendance,
                LatestBodyMetric = latestMetric,
                UpcomingSchedule = schedule,
                RecentNotifications = notifications
            });
        }

        /// <summary>
        /// Gym contact fields that are actually stored, plus help/privacy URLs from web config when they are real HTTP(S) URLs.
        /// </summary>
        [HttpGet("support")]
        public async Task<ActionResult<MeSupportDto>> GetSupport(CancellationToken cancellationToken)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            var settings = await _db.GymSettings.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == 1, cancellationToken);

            var orgId = await _db.Users.AsNoTracking()
                .Where(u => u.Id == userId.Value)
                .Select(u => u.OrganizationId)
                .FirstOrDefaultAsync(cancellationToken);

            string? orgName = null;
            if (orgId is int oid)
            {
                orgName = await _db.Organizations.AsNoTracking()
                    .Where(o => o.Id == oid)
                    .Select(o => o.Name)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            if (string.IsNullOrWhiteSpace(orgName))
            {
                orgName = await _db.Organizations.AsNoTracking()
                    .OrderBy(o => o.Id)
                    .Select(o => o.Name)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            var branchQuery = _db.Branches.AsNoTracking().Where(b => b.IsActive);
            if (orgId is int orgFilter)
                branchQuery = branchQuery.Where(b => b.OrganizationId == null || b.OrganizationId == orgFilter);

            var branches = await branchQuery
                .OrderBy(b => b.Id)
                .Select(b => new { b.ContactNumber, b.Address })
                .ToListAsync(cancellationToken);

            var branch = branches.FirstOrDefault(b =>
                    !string.IsNullOrWhiteSpace(b.ContactNumber) || !string.IsNullOrWhiteSpace(b.Address))
                ?? branches.FirstOrDefault();

            var snapshot = MemberSupportComposer.Compose(
                settings?.GymName,
                orgName,
                settings?.EmailFromAddress,
                settings?.WhatsAppSenderId,
                branch?.ContactNumber,
                branch?.Address,
                _configuration["ClientApp:PublicBaseUrl"],
                _configuration["ClientApp:PrivacyPolicyUrl"]);

            return Ok(new MeSupportDto
            {
                GymName = snapshot.GymName,
                Email = snapshot.Email,
                Phone = snapshot.Phone,
                Address = snapshot.Address,
                WhatsApp = snapshot.WhatsApp,
                HelpCenterUrl = snapshot.HelpCenterUrl,
                PrivacyPolicyUrl = snapshot.PrivacyPolicyUrl,
            });
        }

        /// <summary>Profile of the authenticated user.</summary>
        [HttpGet("profile")]
        public async Task<ActionResult<MeProfileDto>> GetProfile()
        {
            var userId = await ResolveProfileUserIdAsync();
            if (userId == null) return Unauthorized();

            var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value);
            if (user == null) return NotFound();

            var auth = await _db.AuthUsers.AsNoTracking().FirstOrDefaultAsync(a => a.UserId == userId.Value);
            return Ok(await BuildProfileDtoAsync(user, auth?.Email));
        }

        /// <summary>Update editable profile fields for the authenticated member.</summary>
        [HttpPut("profile")]
        public async Task<ActionResult<MeProfileDto>> UpdateProfile(
            [FromBody] MeUpdateProfileDto dto,
            CancellationToken cancellationToken = default)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);
            if (user == null) return NotFound();

            if (!string.IsNullOrWhiteSpace(dto.FirstName))
                user.FirstName = dto.FirstName.Trim();
            if (!string.IsNullOrWhiteSpace(dto.LastName))
                user.LastName = dto.LastName.Trim();
            if (dto.Phone != null)
            {
                try
                {
                    var normalized = PhoneNumberValidator.NormalizeRequiredPhone(dto.Phone);
                    await _mobileAvailability.EnsureAvailableOrThrowAsync(normalized, userId.Value, cancellationToken);
                    user.Phone = normalized;
                }
                catch (ArgumentException ex)
                {
                    return BadRequest(new { message = ex.Message });
                }
                catch (ConflictException ex)
                {
                    return Conflict(new { message = ex.Message });
                }
            }
            if (dto.ProfilePictureUrl != null)
            {
                var previous = user.ProfilePictureUrl;
                var next = string.IsNullOrWhiteSpace(dto.ProfilePictureUrl)
                    ? null
                    : dto.ProfilePictureUrl.Trim();
                if (!string.Equals(previous, next, StringComparison.OrdinalIgnoreCase))
                    _imageStorage.TryDeleteManagedImage(previous);
                user.ProfilePictureUrl = next;
            }

            await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            var auth = await _db.AuthUsers.AsNoTracking().FirstOrDefaultAsync(a => a.UserId == userId.Value, cancellationToken);
            return Ok(await BuildProfileDtoAsync(user, auth?.Email, cancellationToken));
        }

        /// <summary>Active or most-recent membership.</summary>
        [HttpGet("membership")]
        public async Task<ActionResult<MeMembershipDto?>> GetMembership()
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            var membership = await GetActiveMembershipAsync(userId.Value);
            return Ok(membership);
        }

        /// <summary>Attendance summary (this month/week/streak + last 30 days flags).</summary>
        [HttpGet("attendance")]
        public async Task<ActionResult<MeAttendanceSummaryDto>> GetAttendance()
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            return Ok(await BuildAttendanceSummaryAsync(userId.Value));
        }

        /// <summary>Body metric history (latest first).</summary>
        [HttpGet("body-metrics")]
        public async Task<ActionResult<IReadOnlyList<MeBodyMetricLogDto>>> GetBodyMetrics(
            [FromQuery] int take = 60,
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            if (take <= 0) take = 60;
            if (take > 365) take = 365;

            var query = _db.BodyMetricsLogs.AsNoTracking()
                .Where(b => b.UserId == userId.Value && !b.IsDeleted);
            if (from.HasValue)
                query = query.Where(b => b.MeasurementDate >= from.Value.Date);
            if (to.HasValue)
            {
                var end = to.Value.Date.AddDays(1);
                query = query.Where(b => b.MeasurementDate < end);
            }

            var rows = await query
                .OrderByDescending(b => b.MeasurementDate)
                .ThenByDescending(b => b.CreatedDate)
                .ThenByDescending(b => b.Id)
                .Take(take)
                .ToListAsync();

            var result = rows.Select(MapMetricLog).ToList();
            return Ok(result);
        }

        [HttpGet("body-metrics/page")]
        public async Task<ActionResult<MeBodyMetricLogPageDto>> GetBodyMetricsPage(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            var result = await _bodyMetricsService.GetBodyMetricsLogsPageAsync(userId.Value, from, to, page, pageSize);
            var ids = result.Items.Select(i => i.Id).ToList();
            var rows = await _db.BodyMetricsLogs.AsNoTracking()
                .Where(b => ids.Contains(b.Id) && b.UserId == userId.Value && !b.IsDeleted)
                .ToListAsync();
            var mapped = result.Items
                .Select(item => rows.FirstOrDefault(r => r.Id == item.Id))
                .Where(row => row != null)
                .Select(row => MapMetricLog(row!))
                .ToList();

            return Ok(new MeBodyMetricLogPageDto
            {
                Items = mapped,
                TotalCount = result.TotalCount,
                Page = result.Page,
                PageSize = result.PageSize,
            });
        }

        /// <summary>Log a body metric checkpoint for the authenticated member.</summary>
        [HttpPost("body-metrics")]
        public async Task<ActionResult<MeBodyMetricLogDto>> CreateBodyMetric([FromBody] CreateMeBodyMetricDto? dto)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();
            if (dto == null)
                return BadRequest(new { message = "Request body is required." });

            var measurementDate = dto.MeasurementDate ?? DateTime.UtcNow;
            var created = await _bodyMetricsService.CreateBodyMetricsLogAsync(new CreateBodyMetricsLogDto
            {
                UserId = userId.Value,
                MeasurementDate = measurementDate,
                WeightKg = dto.WeightKg,
                BodyFatPct = dto.BodyFatPct,
                MuscleMassKg = dto.MuscleMassKg,
                SkeletalMuscleMassKg = dto.SkeletalMuscleMassKg,
                FatFreeMassKg = dto.FatFreeMassKg,
                VisceralFatValue = dto.VisceralFatValue,
                VisceralFatUnit = dto.VisceralFatUnit,
                HeightCm = dto.HeightCm,
                NeckCm = dto.NeckCm,
                ShouldersCm = dto.ShouldersCm,
                ChestCm = dto.ChestCm,
                WaistCm = dto.WaistCm,
                HipsCm = dto.HipsCm,
                BicepsCm = dto.BicepsCm,
                LeftBicepsCm = dto.LeftBicepsCm,
                RightBicepsCm = dto.RightBicepsCm,
                ForearmsCm = dto.ForearmsCm,
                LeftForearmCm = dto.LeftForearmCm,
                RightForearmCm = dto.RightForearmCm,
                ThighsCm = dto.ThighsCm,
                LeftThighCm = dto.LeftThighCm,
                RightThighCm = dto.RightThighCm,
                CalvesCm = dto.CalvesCm,
                LeftCalfCm = dto.LeftCalfCm,
                RightCalfCm = dto.RightCalfCm,
                Notes = dto.Notes?.Trim(),
                MeasurementNotes = dto.MeasurementNotes?.Trim(),
                MeasurementSource = dto.MeasurementSource,
                DeviceName = dto.DeviceName,
                ClientRequestId = dto.ClientRequestId,
                SourceRecordId = dto.SourceRecordId,
                OriginalUnit = dto.OriginalUnit,
                MeasurementType = dto.MeasurementType,
            }, userId.Value).ConfigureAwait(false);

            var row = await _db.BodyMetricsLogs.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == created.Id && b.UserId == userId.Value)
                .ConfigureAwait(false);
            if (row == null)
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Could not load saved metric." });

            return Ok(MapMetricLog(row));
        }

        [HttpPut("body-metrics/{id:int}")]
        public async Task<ActionResult<MeBodyMetricLogDto>> UpdateBodyMetric(int id, [FromBody] UpdateMeBodyMetricDto? dto)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();
            if (dto == null)
                return BadRequest(new { message = "Request body is required." });

            var existing = await _db.BodyMetricsLogs.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id && !b.IsDeleted);
            if (existing == null || existing.UserId != userId.Value)
                return Forbid();

            var updated = await _bodyMetricsService.UpdateBodyMetricsLogAsync(id, dto, userId.Value.ToString());
            if (updated == null)
                return NotFound();

            var row = await _db.BodyMetricsLogs.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId.Value && !b.IsDeleted);
            if (row == null)
                return NotFound();
            return Ok(MapMetricLog(row));
        }

        [HttpDelete("body-metrics/{id:int}")]
        public async Task<IActionResult> DeleteBodyMetric(int id)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            var existing = await _db.BodyMetricsLogs.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id && !b.IsDeleted);
            if (existing == null || existing.UserId != userId.Value)
                return Forbid();

            var deleted = await _bodyMetricsService.DeleteBodyMetricsLogAsync(id, userId.Value.ToString());
            if (!deleted)
                return NotFound();
            return NoContent();
        }

        /// <summary>Notifications for this user (latest first).</summary>
        [HttpGet("notifications")]
        public async Task<ActionResult<IReadOnlyList<MeNotificationDto>>> GetNotifications([FromQuery] int take = 30)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            if (take <= 0) take = 30;
            if (take > 200) take = 200;

            var notifications = await _db.Notifications.AsNoTracking()
                .Where(n => n.UserId == userId.Value)
                .OrderByDescending(n => n.CreatedDate)
                .Take(take)
                .ToListAsync();

            return Ok(notifications.Select(MapNotification).ToList());
        }

        /// <summary>Mark every unread in-app notification as read for the logged-in member.</summary>
        [HttpPost("notifications/read-all")]
        public async Task<IActionResult> MarkAllNotificationsRead()
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            await _db.Notifications
                .Where(n => n.UserId == userId.Value && !n.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true))
                .ConfigureAwait(false);

            return NoContent();
        }

        /// <summary>Mark a notification as read (must belong to the logged-in member).</summary>
        [HttpPost("notifications/{id:int}/read")]
        public async Task<IActionResult> MarkNotificationRead(int id)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            var row = await _db.Notifications
                .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId.Value)
                .ConfigureAwait(false);
            if (row == null) return NotFound();

            if (!row.IsRead)
            {
                row.IsRead = true;
                await _db.SaveChangesAsync().ConfigureAwait(false);
            }

            return NoContent();
        }

        /// <summary>Outbound email / SMS opt-in for the authenticated member.</summary>
        [HttpGet("notification-preferences")]
        public async Task<ActionResult<MeNotificationPreferencesDto>> GetNotificationPreferences(CancellationToken cancellationToken = default)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            var prefs = await _db.Users.AsNoTracking()
                .Where(u => u.Id == userId.Value && !u.IsDeleted)
                .Select(u => new MeNotificationPreferencesDto
                {
                    ReceiveEmailNotifications = u.ReceiveEmailNotifications,
                    ReceiveSmsNotifications = u.ReceiveSmsNotifications,
                })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (prefs == null) return NotFound();
            return Ok(prefs);
        }

        /// <summary>Update outbound email / SMS opt-in for the authenticated member.</summary>
        [HttpPut("notification-preferences")]
        public async Task<ActionResult<MeNotificationPreferencesDto>> UpdateNotificationPreferences(
            [FromBody] MeUpdateNotificationPreferencesDto? dto,
            CancellationToken cancellationToken = default)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();
            if (dto == null)
                return BadRequest(new { message = "Request body is required." });

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId.Value && !u.IsDeleted, cancellationToken);
            if (user == null) return NotFound();

            user.ReceiveEmailNotifications = dto.ReceiveEmailNotifications;
            user.ReceiveSmsNotifications = dto.ReceiveSmsNotifications;
            await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            return Ok(new MeNotificationPreferencesDto
            {
                ReceiveEmailNotifications = user.ReceiveEmailNotifications,
                ReceiveSmsNotifications = user.ReceiveSmsNotifications,
            });
        }

        /// <summary>Workout plans assigned to the member via active <see cref="UserSchedule"/> rows.</summary>
        [HttpGet("workout-plans")]
        public async Task<ActionResult<IReadOnlyList<MeWorkoutPlanSummaryDto>>> GetWorkoutPlans()
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            var assignedPlanIds = await _db.UserSchedules.AsNoTracking()
                .Where(s => s.UserId == userId.Value && s.IsActive)
                .Select(s => s.WorkoutPlanId)
                .Distinct()
                .ToListAsync()
                .ConfigureAwait(false);

            if (assignedPlanIds.Count == 0)
                return Ok(Array.Empty<MeWorkoutPlanSummaryDto>());

            var rows = await _db.WorkoutPlans.AsNoTracking()
                .Where(p => assignedPlanIds.Contains(p.Id) && p.IsActive && !p.IsDeleted)
                .OrderBy(p => p.Name)
                .Select(p => new MeWorkoutPlanSummaryDto
                {
                    Id = p.Id,
                    PlanName = p.Name,
                    WorkoutType = p.WorkoutType.ToString(),
                    DifficultyLevel = p.DifficultyLevel,
                    DurationMinutes = p.Duration,
                    Description = p.Description,
                    ExerciseCount = p.WorkoutPlanExercises.Count(e => !e.IsDeleted),
                    Goal = p.Goal,
                    DurationDays = p.DurationDays,
                    WorkoutsPerWeek = p.WorkoutsPerWeek
                })
                .ToListAsync()
                .ConfigureAwait(false);

            return Ok(rows);
        }

        /// <summary>All assigned programs with weekly time slots and every plan day / exercise (member hub).</summary>
        [HttpGet("workout-program")]
        public async Task<ActionResult<MeWorkoutProgramDto>> GetWorkoutProgram()
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            var assignedPlanIds = await _db.UserSchedules.AsNoTracking()
                .Where(s => s.UserId == userId.Value && s.IsActive)
                .Select(s => s.WorkoutPlanId)
                .Distinct()
                .ToListAsync()
                .ConfigureAwait(false);

            if (assignedPlanIds.Count == 0)
                return Ok(new MeWorkoutProgramDto { Programs = Array.Empty<MeAssignedProgramDto>() });

            var allSchedules = await _db.UserSchedules.AsNoTracking()
                .Where(s => s.UserId == userId.Value && s.IsActive && assignedPlanIds.Contains(s.WorkoutPlanId))
                .OrderBy(s => s.WorkoutPlanId)
                .ThenBy(s => s.DayOfWeek)
                .ThenBy(s => s.StartTime)
                .ToListAsync()
                .ConfigureAwait(false);

            var trainerIds = allSchedules.Where(s => s.TrainerId != null).Select(s => s.TrainerId!.Value).Distinct().ToList();
            var trainerNames = new Dictionary<int, string?>();
            if (trainerIds.Count > 0)
            {
                var trainers = await _db.Trainers.AsNoTracking()
                    .Where(t => trainerIds.Contains(t.Id))
                    .ToListAsync()
                    .ConfigureAwait(false);
                var userIds = trainers.Select(t => t.UserId).Distinct().ToList();
                var users = await _db.Users.AsNoTracking()
                    .Where(u => userIds.Contains(u.Id))
                    .ToDictionaryAsync(u => u.Id, u => u)
                    .ConfigureAwait(false);
                foreach (var t in trainers)
                {
                    if (users.TryGetValue(t.UserId, out var u))
                        trainerNames[t.Id] = $"{u.FirstName} {u.LastName}".Trim();
                    else
                        trainerNames[t.Id] = null;
                }
            }

            var programs = new List<MeAssignedProgramDto>();

            foreach (var planId in assignedPlanIds.OrderBy(id => id))
            {
                var plan = await _db.WorkoutPlans.AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == planId && !p.IsDeleted && p.IsActive)
                    .ConfigureAwait(false);
                if (plan == null) continue;

                var slots = allSchedules
                    .Where(s => s.WorkoutPlanId == planId)
                    .Select(s => new MeMemberScheduleSlotDto
                    {
                        ScheduleId = s.Id,
                        ScheduleType = s.ScheduleType.ToString(),
                        DayOfWeek = (int)s.DayOfWeek,
                        StartTime = s.StartTime.ToString(@"hh\:mm"),
                        EndTime = s.EndTime.ToString(@"hh\:mm"),
                        TrainerName = s.TrainerId.HasValue && trainerNames.TryGetValue(s.TrainerId.Value, out var nm) ? nm : null
                    })
                    .ToList();

                var allLines = await _db.WorkoutPlanExercises.AsNoTracking()
                    .Where(e => e.WorkoutPlanId == planId && !e.IsDeleted)
                    .Include(e => e.Exercise)
                    .ThenInclude(ex => ex.BodyPart)
                    .OrderBy(e => e.Order)
                    .ToListAsync()
                    .ConfigureAwait(false);

                var planDays = await _db.WorkoutPlanDays.AsNoTracking()
                    .Where(d => d.WorkoutPlanId == planId && !d.IsDeleted)
                    .OrderBy(d => d.DayNumber)
                    .ThenBy(d => d.OrderIndex)
                    .ToListAsync()
                    .ConfigureAwait(false);

                var hasDayAssigned = allLines.Any(e => e.WorkoutPlanDayId != null);
                var dayOutlines = new List<MePlanDayOutlineDto>();
                var exerciseIds = allLines.Select(x => x.ExerciseId).Distinct().ToList();
                var lastByExercise = await GetLastLogByExerciseAsync(userId.Value, exerciseIds).ConfigureAwait(false);

                if (!hasDayAssigned)
                {
                    dayOutlines.Add(new MePlanDayOutlineDto
                    {
                        PlanDayId = 0,
                        DayNumber = 0,
                        Name = "Full program",
                        IsRestDay = false,
                        FocusArea = null,
                        Exercises = MapMeExerciseLines(allLines.OrderBy(e => e.Order), lastByExercise)
                    });
                }
                else
                {
                    foreach (var pd in planDays)
                    {
                        if (pd.IsRestDay)
                        {
                            dayOutlines.Add(new MePlanDayOutlineDto
                            {
                                PlanDayId = pd.Id,
                                DayNumber = pd.DayNumber,
                                Name = string.IsNullOrWhiteSpace(pd.Name) ? $"Day {pd.DayNumber}" : pd.Name,
                                IsRestDay = true,
                                FocusArea = pd.FocusArea,
                                Exercises = Array.Empty<MeWorkoutExerciseLineDto>()
                            });
                            continue;
                        }

                        var forDay = allLines.Where(e => e.WorkoutPlanDayId == pd.Id).OrderBy(e => e.Order).ToList();
                        if (forDay.Count == 0)
                            continue;

                        dayOutlines.Add(new MePlanDayOutlineDto
                        {
                            PlanDayId = pd.Id,
                            DayNumber = pd.DayNumber,
                            Name = string.IsNullOrWhiteSpace(pd.Name) ? $"Day {pd.DayNumber}" : pd.Name,
                            IsRestDay = false,
                            FocusArea = pd.FocusArea,
                            Exercises = MapMeExerciseLines(forDay, lastByExercise)
                        });
                    }

                    var orphanLines = allLines.Where(e => e.WorkoutPlanDayId == null).OrderBy(e => e.Order).ToList();
                    if (orphanLines.Count > 0)
                    {
                        dayOutlines.Add(new MePlanDayOutlineDto
                        {
                            PlanDayId = 0,
                            DayNumber = 99,
                            Name = "Additional exercises",
                            IsRestDay = false,
                            FocusArea = null,
                            Exercises = MapMeExerciseLines(orphanLines, lastByExercise)
                        });
                    }
                }

                var totalExercises = dayOutlines.Sum(d => d.Exercises.Count);
                var planSummary = new MeWorkoutPlanSummaryDto
                {
                    Id = plan.Id,
                    PlanName = plan.Name,
                    WorkoutType = plan.WorkoutType.ToString(),
                    DifficultyLevel = plan.DifficultyLevel,
                    DurationMinutes = plan.Duration > 0 ? plan.Duration : null,
                    Description = plan.Description,
                    ExerciseCount = totalExercises,
                    Goal = plan.Goal,
                    DurationDays = plan.DurationDays,
                    WorkoutsPerWeek = plan.WorkoutsPerWeek
                };

                programs.Add(new MeAssignedProgramDto
                {
                    Plan = planSummary,
                    ScheduleSlots = slots,
                    Days = dayOutlines
                });
            }

            programs.Sort((a, b) => string.CompareOrdinal(a.Plan.PlanName, b.Plan.PlanName));
            return Ok(new MeWorkoutProgramDto { Programs = programs });
        }

        /// <summary>Active diet plan assigned to the member (meals included).</summary>
        [HttpGet("diet-plan")]
        public async Task<ActionResult<MeDietPlanDto>> GetDietPlan()
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            var today = DateTime.UtcNow.Date;
            var assignment = await _db.UserDietPlans.AsNoTracking()
                .Include(u => u.DietPlan)
                    .ThenInclude(d => d.DietMeals)
                    .ThenInclude(m => m.DietMealItems)
                .Where(u => u.UserId == userId.Value
                    && u.IsActive
                    && !u.IsDeleted
                    && u.DietPlan.IsActive
                    && !u.DietPlan.IsDeleted
                    && u.StartDate.Date <= today
                    && (u.EndDate == null || u.EndDate.Value.Date >= today))
                .OrderByDescending(u => u.StartDate)
                .FirstOrDefaultAsync()
                .ConfigureAwait(false);

            // No active assignment is normal — do not use 404 (clients treat it as a broken route).
            if (assignment?.DietPlan == null)
                return NoContent();

            var plan = assignment.DietPlan;
            return Ok(new MeDietPlanDto
            {
                AssignmentId = assignment.Id,
                DietPlanId = plan.Id,
                PlanName = plan.PlanName,
                GoalType = plan.GoalType,
                Calories = plan.Calories,
                ProteinGrams = plan.ProteinGrams,
                CarbsGrams = plan.CarbsGrams,
                FatsGrams = plan.FatsGrams,
                Description = plan.Description,
                AssignmentNotes = assignment.Notes,
                StartDate = assignment.StartDate,
                EndDate = assignment.EndDate,
                Meals = plan.DietMeals
                    .OrderBy(m => m.MealOrder)
                    .Select(m => new MeDietMealDto
                    {
                        Id = m.Id,
                        MealName = m.MealName,
                        MealOrder = m.MealOrder,
                        Items = m.DietMealItems
                            .Select(i => new MeDietMealItemDto
                            {
                                Id = i.Id,
                                FoodName = i.FoodName,
                                Quantity = i.Quantity,
                                Calories = i.Calories,
                                ProteinGrams = i.ProteinGrams,
                                CarbsGrams = i.CarbsGrams,
                                FatsGrams = i.FatsGrams
                            })
                            .ToList()
                    })
                    .ToList()
            });
        }

        /// <summary>
        /// Plan exercises plus last logged weight/reps. When the plan splits by <c>WorkoutPlanDay</c>, only today's
        /// block is returned (local weekday from <paramref name="utcOffsetMinutes"/>; default 0 = UTC).
        /// </summary>
        [HttpGet("workout-plans/{planId:int}/session")]
        public async Task<ActionResult<MeWorkoutSessionTemplateDto>> GetWorkoutSessionTemplate(
            [FromRoute] int planId,
            [FromQuery] int? utcOffsetMinutes = null)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            var plan = await _db.WorkoutPlans.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == planId && !p.IsDeleted && p.IsActive);
            if (plan == null) return NotFound();

            var offset = utcOffsetMinutes ?? 0;
            var schedule = await _scheduleResolver
                .ResolveForUserAsync(planId, userId.Value, DateTime.UtcNow, offset)
                .ConfigureAwait(false);
            var resolved = schedule.Resolved;
            var effectiveWarmups = schedule.Warmups;
            var effectiveStretches = schedule.Stretches;

            var localDow = LocalDayOfWeekFromUtcOffset(utcOffsetMinutes);
            var hasAnyScheduleForPlan = await _db.UserSchedules.AsNoTracking().AnyAsync(s =>
                s.UserId == userId.Value
                && s.WorkoutPlanId == planId
                && s.IsActive).ConfigureAwait(false);
            var hasScheduleThisLocalWeekday = await _db.UserSchedules.AsNoTracking().AnyAsync(s =>
                s.UserId == userId.Value
                && s.WorkoutPlanId == planId
                && s.IsActive
                && s.DayOfWeek == localDow).ConfigureAwait(false);
            var isScheduledToday = !hasAnyScheduleForPlan || hasScheduleThisLocalWeekday;

            var filteredToToday = resolved.PlanDay != null
                || WorkoutPlanTemplateModes.Normalize(plan.TemplateMode) != WorkoutPlanTemplateModes.Legacy;
            var isRestDay = resolved.IsRestDay;
            var todayDayName = resolved.PlanDay != null && !string.IsNullOrWhiteSpace(resolved.PlanDay.Name)
                ? resolved.PlanDay.Name
                : null;

            List<WorkoutPlanExercise> lineEntities;
            if (resolved.CurrentProgramDay < 1)
            {
                lineEntities = new List<WorkoutPlanExercise>();
            }
            else if (resolved.Exercises.Count > 0)
            {
                lineEntities = await _db.WorkoutPlanExercises.AsNoTracking()
                    .Where(e => resolved.Exercises.Select(x => x.Id).Contains(e.Id))
                    .Include(e => e.Exercise)
                    .ThenInclude(ex => ex.BodyPart)
                    .OrderBy(e => e.Order)
                    .ToListAsync()
                    .ConfigureAwait(false);
            }
            else if (!isRestDay)
            {
                lineEntities = await _db.WorkoutPlanExercises.AsNoTracking()
                    .Where(e => e.WorkoutPlanId == planId && !e.IsDeleted)
                    .Include(e => e.Exercise)
                    .ThenInclude(ex => ex.BodyPart)
                    .OrderBy(e => e.Order)
                    .ToListAsync()
                    .ConfigureAwait(false);
                filteredToToday = false;
                todayDayName = null;
            }
            else
            {
                lineEntities = new List<WorkoutPlanExercise>();
            }

            var exerciseIds = lineEntities.Select(x => x.ExerciseId).Distinct().ToList();
            var lastByExercise = await GetLastLogByExerciseAsync(userId.Value, exerciseIds).ConfigureAwait(false);

            var exercises = lineEntities.Select(wpe =>
            {
                DateTime? lastDate = null;
                decimal? lastWeight = null;
                int? lastReps = null;
                if (lastByExercise.TryGetValue(wpe.ExerciseId, out var last))
                {
                    lastDate = last.SessionDate;
                    lastWeight = last.WeightUsed;
                    lastReps = last.RepsDone;
                }

                return new MeWorkoutExerciseLineDto
                {
                    PlanExerciseId = wpe.Id,
                    ExerciseId = wpe.ExerciseId,
                    ExerciseName = wpe.Exercise.Name,
                    BodyPartName = wpe.Exercise.BodyPart?.Name,
                    Order = wpe.Order,
                    TargetSets = wpe.Sets,
                    TargetReps = wpe.Reps,
                    RestSeconds = wpe.RestBetweenSets,
                    SuggestedWeight = wpe.Weight,
                    LastSessionDateUtc = lastDate,
                    LastWeightUsed = lastWeight,
                    LastRepsDone = lastReps
                };
            }).ToList();

            string? categoryName = null;
            if (plan.WorkoutCategoryId is > 0)
            {
                categoryName = await _db.WorkoutCategories.AsNoTracking()
                    .Where(c => c.Id == plan.WorkoutCategoryId.Value)
                    .Select(c => c.Name)
                    .FirstOrDefaultAsync()
                    .ConfigureAwait(false);
            }

            var warmupSec = effectiveWarmups.Sum(w => w.DurationSeconds);
            var stretchSec = effectiveStretches.Sum(s => s.DurationSeconds);
            var exerciseSec = exercises.Sum(e => e.TargetSets * (45 + e.RestSeconds));
            var estimatedDuration = warmupSec + stretchSec + exerciseSec;

            var summary = new MeWorkoutPlanSummaryDto
            {
                Id = plan.Id,
                PlanName = plan.Name,
                WorkoutType = plan.WorkoutType.ToString(),
                DifficultyLevel = plan.DifficultyLevel,
                DurationMinutes = plan.Duration > 0 ? plan.Duration : null,
                Description = plan.Description,
                ExerciseCount = exercises.Count,
                WarmupCount = effectiveWarmups.Count,
                StretchCount = effectiveStretches.Count,
                EstimatedDurationSeconds = estimatedDuration,
                WorkoutCategoryName = categoryName,
            };

            return Ok(new MeWorkoutSessionTemplateDto
            {
                Plan = summary,
                Warmups = effectiveWarmups
                    .Select(w => new MeWorkoutWarmupLineDto
                    {
                        PlanWarmupId = w.Id,
                        WarmupId = w.WarmupId,
                        Name = w.Name,
                        Description = w.Description,
                        VideoUrl = w.VideoUrl,
                        DurationSeconds = w.DurationSeconds,
                        BodyPart = w.BodyPart,
                        DisplayOrder = w.DisplayOrder,
                    })
                    .ToList(),
                Exercises = exercises,
                Stretches = effectiveStretches
                    .Select(s => new MeWorkoutStretchLineDto
                    {
                        PlanStretchId = s.Id,
                        StretchId = s.StretchId,
                        Name = s.Name,
                        Description = s.Description,
                        VideoUrl = s.VideoUrl,
                        DurationSeconds = s.DurationSeconds,
                        BodyPart = s.BodyPart,
                        DisplayOrder = s.DisplayOrder,
                    })
                    .ToList(),
                WorkoutCategoryId = plan.WorkoutCategoryId,
                WorkoutCategoryName = categoryName,
                EstimatedDurationSeconds = estimatedDuration,
                WarmupCount = effectiveWarmups.Count,
                StretchCount = effectiveStretches.Count,
                FilteredToToday = filteredToToday,
                IsRestDay = isRestDay,
                TodayDayName = todayDayName,
                IsScheduledToday = isScheduledToday,
                TemplateMode = resolved.TemplateMode,
                CurrentProgramWeek = resolved.CurrentProgramWeek,
                CurrentProgramDay = resolved.CurrentProgramDay,
                TemplateWeekCount = plan.TemplateWeekCount,
                PlanVersion = plan.Version,
            });
        }

        /// <summary>Complete a strength session — creates <see cref="WorkoutSession"/> and <see cref="WorkoutLog"/> rows.</summary>
        [HttpPost("workout-sessions/complete")]
        public async Task<ActionResult<MeWorkoutSessionCompletedDto>> CompleteWorkoutSession(
            [FromBody] MeCompleteWorkoutSessionDto dto,
            CancellationToken cancellationToken = default)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            if (dto.WorkoutPlanId <= 0)
                return BadRequest(new { message = "WorkoutPlanId is required." });

            var planExists = await _db.WorkoutPlans.AsNoTracking()
                .AnyAsync(p => p.Id == dto.WorkoutPlanId && !p.IsDeleted && p.IsActive, cancellationToken)
                .ConfigureAwait(false);
            if (!planExists)
                return BadRequest(new { message = "Workout plan was not found or is inactive." });

            var sets = dto.Sets?.Where(s => s.ExerciseId > 0 && s.SetNumber > 0 && s.RepsDone >= 0).ToList()
                       ?? new List<MeWorkoutSetEntryDto>();
            if (sets.Count == 0)
                return BadRequest(new { message = "Log at least one set (exercise, set #, reps)." });

            var session = new WorkoutSession
            {
                UserId = userId.Value,
                WorkoutPlanId = dto.WorkoutPlanId,
                SessionDate = DateTime.UtcNow,
                IsCompleted = true,
                DurationMinutes = dto.DurationMinutes,
                Notes = null
            };

            await _db.WorkoutSessions.AddAsync(session, cancellationToken).ConfigureAwait(false);
            await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            foreach (var s in sets)
            {
                await _db.WorkoutLogs.AddAsync(new WorkoutLog
                {
                    WorkoutSessionId = session.Id,
                    ExerciseId = s.ExerciseId,
                    SetNumber = s.SetNumber,
                    RepsDone = s.RepsDone,
                    WeightUsed = s.WeightUsed,
                    Notes = null,
                    CreatedDate = DateTime.UtcNow
                }, cancellationToken).ConfigureAwait(false);
            }

            await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            return Ok(new MeWorkoutSessionCompletedDto
            {
                SessionId = session.Id,
                SetsLogged = sets.Count
            });
        }

        /// <summary>This member's recorded progress compared across workout cycles, including admin restarts.</summary>
        [HttpGet("workout-cycle-progress")]
        public async Task<ActionResult<MemberCycleProgressReportDto>> GetWorkoutCycleProgress(
            [FromQuery] int utcOffsetMinutes = 0,
            CancellationToken cancellationToken = default)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();
            return Ok(await _cycleProgress.GetForUserAsync(userId.Value, utcOffsetMinutes, userId, false, cancellationToken));
        }

        [HttpPost("workout-checkpoints/{id:int}/complete")]
        public async Task<ActionResult<MemberWorkoutCheckpointDto>> CompleteWorkoutCheckpoint(
            int id,
            [FromBody] CompleteMemberCheckpointDto dto,
            CancellationToken cancellationToken = default)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();
            try
            {
                return Ok(await _checkpoints.CompleteAsync(userId.Value, id, dto ?? new CompleteMemberCheckpointDto(), cancellationToken));
            }
            catch (NotFoundException ex) { return NotFound(new { message = ex.Message }); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
        }

        [HttpPost("workout-checkpoints/{id:int}/skip")]
        public async Task<ActionResult<MemberWorkoutCheckpointDto>> SkipWorkoutCheckpoint(
            int id,
            [FromBody] SkipMemberCheckpointDto dto,
            CancellationToken cancellationToken = default)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();
            try
            {
                return Ok(await _checkpoints.SkipAsync(userId.Value, id, dto ?? new SkipMemberCheckpointDto(), cancellationToken));
            }
            catch (NotFoundException ex) { return NotFound(new { message = ex.Message }); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
        }

        /// <summary>Completed workout sessions for this member (latest first).</summary>
        [HttpGet("workout-sessions")]
        public async Task<ActionResult<IReadOnlyList<MeWorkoutSessionSummaryDto>>> GetWorkoutSessions(
            [FromQuery] int take = 40,
            CancellationToken cancellationToken = default)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            if (take <= 0) take = 40;
            if (take > 200) take = 200;

            var sessions = await _db.WorkoutSessions.AsNoTracking()
                .Where(ws => ws.UserId == userId && !ws.IsDeleted && ws.IsCompleted)
                .OrderByDescending(ws => ws.SessionDate)
                .Take(take)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (sessions.Count == 0)
                return Ok(Array.Empty<MeWorkoutSessionSummaryDto>());

            var planIds = sessions.Where(s => s.WorkoutPlanId.HasValue).Select(s => s.WorkoutPlanId!.Value).Distinct().ToList();
            var planNames = planIds.Count == 0
                ? new Dictionary<int, string>()
                : await _db.WorkoutPlans.AsNoTracking()
                    .Where(p => planIds.Contains(p.Id))
                    .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken)
                    .ConfigureAwait(false);

            var facts = await LoadPerformedWorkAsync(sessions.Select(s => s.Id).ToList(), cancellationToken).ConfigureAwait(false);
            return Ok(sessions.Select(ws => MapSessionSummary(ws, planNames, facts)).ToList());
        }

        /// <summary>Completed sessions for a date window. Truncated is true when more rows match than take.</summary>
        [HttpGet("workout-sessions/page")]
        public async Task<ActionResult<MeWorkoutHistoryPageDto>> GetWorkoutSessionPage(
            [FromQuery] int take = 200,
            [FromQuery] DateTime? fromLocalDate = null,
            [FromQuery] int utcOffsetMinutes = 0,
            CancellationToken cancellationToken = default)
        {
            var userId = ResolveUserIdFromClaims();
            if (userId == null) return Unauthorized();

            if (take <= 0) take = 200;
            if (take > 200) take = 200;

            var query = _db.WorkoutSessions.AsNoTracking()
                .Where(ws => ws.UserId == userId && !ws.IsDeleted && ws.IsCompleted);

            if (fromLocalDate.HasValue)
            {
                var from = fromLocalDate.Value.Date;
                var utcStart = from.AddMinutes(-utcOffsetMinutes);
                query = query.Where(ws =>
                    (ws.WorkoutDate != null && ws.WorkoutDate >= from)
                    || (ws.WorkoutDate == null && ws.SessionDate >= utcStart));
            }

            var total = await query.CountAsync(cancellationToken).ConfigureAwait(false);
            var sessions = await query
                .OrderByDescending(ws => ws.SessionDate)
                .Take(take)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var planIds = sessions.Where(s => s.WorkoutPlanId.HasValue).Select(s => s.WorkoutPlanId!.Value).Distinct().ToList();
            var planNames = planIds.Count == 0
                ? new Dictionary<int, string>()
                : await _db.WorkoutPlans.AsNoTracking()
                    .Where(p => planIds.Contains(p.Id))
                    .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken)
                    .ConfigureAwait(false);

            var facts = await LoadPerformedWorkAsync(sessions.Select(s => s.Id).ToList(), cancellationToken).ConfigureAwait(false);
            var mapped = sessions.Select(ws => MapSessionSummary(ws, planNames, facts)).ToList();

            return Ok(new MeWorkoutHistoryPageDto
            {
                Sessions = mapped,
                TotalMatching = total,
                Returned = mapped.Count,
                Truncated = total > mapped.Count,
                Take = take,
            });
        }

        private async Task<Dictionary<int, (GymManagement.Core.Workouts.RecordedWork Work, int? TrainingMinutes)>> LoadPerformedWorkAsync(
            IReadOnlyList<int> sessionIds,
            CancellationToken cancellationToken)
        {
            if (sessionIds.Count == 0)
                return new Dictionary<int, (GymManagement.Core.Workouts.RecordedWork Work, int? TrainingMinutes)>();

            var trackedRows = await _db.WorkoutSessionExercises.AsNoTracking()
                .Where(x => sessionIds.Contains(x.WorkoutSessionId))
                .Select(x => new { x.WorkoutSessionId, x.IsCompleted, x.ActualWeight, x.ActualReps, x.CompletedAt })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
            var logs = await _db.WorkoutLogs.AsNoTracking()
                .Where(wl => sessionIds.Contains(wl.WorkoutSessionId))
                .Select(wl => new { wl.WorkoutSessionId, wl.WeightUsed, wl.RepsDone })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var result = new Dictionary<int, (GymManagement.Core.Workouts.RecordedWork Work, int? TrainingMinutes)>();
            foreach (var id in sessionIds)
            {
                var tracked = trackedRows.Where(x => x.WorkoutSessionId == id).ToList();
                var trackedCompleted = tracked
                    .Where(x => x.IsCompleted)
                    .Select(x => new GymManagement.Core.Workouts.PerformedSet(x.ActualWeight, x.ActualReps))
                    .ToList();
                var logSets = logs
                    .Where(x => x.WorkoutSessionId == id)
                    .Select(x => new GymManagement.Core.Workouts.PerformedSet(x.WeightUsed, x.RepsDone))
                    .ToList();
                result[id] = (
                    GymManagement.Core.Workouts.RecordedWork.FromSources(
                        tracked.Count > 0, tracked.Count, trackedCompleted, logSets),
                    GymManagement.Core.Workouts.MemberWorkoutHistoryRules.TrainingDurationMinutes(
                        tracked.Where(x => x.IsCompleted).Select(x => x.CompletedAt)));
            }

            return result;
        }

        private static MeWorkoutSessionSummaryDto MapSessionSummary(
            WorkoutSession ws,
            IReadOnlyDictionary<int, string> planNames,
            IReadOnlyDictionary<int, (GymManagement.Core.Workouts.RecordedWork Work, int? TrainingMinutes)> facts)
        {
            facts.TryGetValue(ws.Id, out var fact);
            var work = fact.Work;
            return new MeWorkoutSessionSummaryDto
            {
                SessionId = ws.Id,
                WorkoutPlanId = ws.WorkoutPlanId,
                PlanName = ws.WorkoutPlanId.HasValue && planNames.TryGetValue(ws.WorkoutPlanId.Value, out var n) ? n : string.Empty,
                SessionDateUtc = ws.SessionDate,
                DurationMinutes = fact.TrainingMinutes ?? ws.DurationMinutes,
                SetsLogged = work.CompletedSets,
                TotalSets = work.TotalSets,
                RecordedVolume = work.Volume,
                VolumeComplete = work.VolumeComplete,
                WorkoutDate = ws.WorkoutDate,
                CompletionPercent = ws.CompletionPercent,
            };
        }

        /// <summary>ISO weekday number Monday = 1 … Sunday = 7 (matches typical <c>WorkoutPlanDay.DayNumber</c>).</summary>
        private static int IsoWeekdayNumber(DayOfWeek day) =>
            day == DayOfWeek.Sunday ? 7 : (int)day;

        private static List<MeWorkoutExerciseLineDto> MapMeExerciseLines(
            IEnumerable<WorkoutPlanExercise> lineEntities,
            Dictionary<int, (DateTime SessionDate, decimal? WeightUsed, int RepsDone)> lastByExercise)
        {
            return lineEntities.Select(wpe =>
            {
                DateTime? lastDate = null;
                decimal? lastWeight = null;
                int? lastReps = null;
                if (lastByExercise.TryGetValue(wpe.ExerciseId, out var last))
                {
                    lastDate = last.SessionDate;
                    lastWeight = last.WeightUsed;
                    lastReps = last.RepsDone;
                }

                return new MeWorkoutExerciseLineDto
                {
                    PlanExerciseId = wpe.Id,
                    ExerciseId = wpe.ExerciseId,
                    ExerciseName = wpe.Exercise.Name,
                    BodyPartName = wpe.Exercise.BodyPart?.Name,
                    Order = wpe.Order,
                    TargetSets = wpe.Sets,
                    TargetReps = wpe.Reps,
                    RestSeconds = wpe.RestBetweenSets,
                    SuggestedWeight = wpe.Weight,
                    LastSessionDateUtc = lastDate,
                    LastWeightUsed = lastWeight,
                    LastRepsDone = lastReps
                };
            }).ToList();
        }

        private static DayOfWeek LocalDayOfWeekFromUtcOffset(int? utcOffsetMinutes) =>
            DateTime.UtcNow.AddMinutes(utcOffsetMinutes ?? 0).DayOfWeek;

        private async Task<Dictionary<int, (DateTime SessionDate, decimal? WeightUsed, int RepsDone)>> GetLastLogByExerciseAsync(
            int userId,
            IReadOnlyList<int> exerciseIds)
        {
            if (exerciseIds.Count == 0)
                return new Dictionary<int, (DateTime SessionDate, decimal? WeightUsed, int RepsDone)>();

            var rows = await (
                from wl in _db.WorkoutLogs.AsNoTracking()
                join ws in _db.WorkoutSessions.AsNoTracking() on wl.WorkoutSessionId equals ws.Id
                where exerciseIds.Contains(wl.ExerciseId) && ws.UserId == userId && !ws.IsDeleted
                select new { wl.ExerciseId, ws.SessionDate, wl.WeightUsed, wl.RepsDone, wl.Id }
            ).ToListAsync().ConfigureAwait(false);

            return rows
                .GroupBy(x => x.ExerciseId)
                .ToDictionary(
                    g => g.Key,
                    g =>
                    {
                        var best = g.OrderByDescending(x => x.SessionDate).ThenByDescending(x => x.Id).First();
                        return (best.SessionDate, best.WeightUsed, best.RepsDone);
                    });
        }

        private int? ResolveUserIdFromClaims()
        {
            // Access token: sub = AuthUser.Id; profile row is JwtClaimTypes.UserId (see JwtTokenService + Program.cs NameClaimType).
            // Using NameIdentifier/sub here loaded Users.Id == auth id and returned the wrong member (e.g. after phone login).
            var profileClaim = User.FindFirst(JwtClaimTypes.UserId)?.Value;
            if (!string.IsNullOrWhiteSpace(profileClaim)
                && int.TryParse(profileClaim.Trim(), out var profileId)
                && profileId > 0)
                return profileId;

            var legacy = User.FindFirst("uid")?.Value ?? User.FindFirst("user_id")?.Value;
            if (int.TryParse(legacy, out var id) && id > 0) return id;
            return null;
        }

        /// <summary>Profile user id from JWT claims, or <see cref="AuthUser.UserId"/> when the claim was omitted.</summary>
        private async Task<int?> ResolveProfileUserIdAsync()
        {
            var fromClaims = ResolveUserIdFromClaims();
            if (fromClaims != null)
                return fromClaims;

            var authUserId = HttpContext.GetJwtAuthUserId();
            if (authUserId == null)
                return null;

            var auth = await _db.AuthUsers.AsNoTracking().FirstOrDefaultAsync(a => a.Id == authUserId.Value);
            return auth?.UserId;
        }

        private async Task<MeMembershipDto?> GetActiveMembershipAsync(int userId)
        {
            var now = DateTime.UtcNow;
            var membership = await _db.UserMemberships.AsNoTracking()
                .Where(m => m.UserId == userId && !m.IsDeleted)
                .OrderByDescending(m => m.EndDate)
                .FirstOrDefaultAsync();

            if (membership == null) return null;

            var plan = await _db.MembershipPlans.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == membership.PlanId);

            var daysRemaining = (membership.EndDate.Date - now.Date).Days;
            return new MeMembershipDto
            {
                Id = membership.Id,
                PlanId = membership.PlanId,
                PlanName = plan?.PlanName ?? "Membership",
                StartDate = membership.StartDate,
                EndDate = membership.EndDate,
                Status = membership.Status.ToString(),
                DaysRemaining = daysRemaining,
                IsExpiringSoon = daysRemaining is >= 0 and <= 7,
                Price = plan?.Price,
                DurationDays = plan?.DurationDays
            };
        }

        private async Task<MeAttendanceSummaryDto> BuildAttendanceSummaryAsync(int userId)
        {
            var now = DateTime.UtcNow;
            var startOfMonth = new DateTime(now.Year, now.Month, 1);
            var startOfWeek = now.Date.AddDays(-(int)now.DayOfWeek);
            var thirtyDaysAgo = now.Date.AddDays(-29);

            var rows = await _db.AttendanceLogs.AsNoTracking()
                .Where(a => a.UserId == userId && !a.IsDeleted && a.AttendanceDate >= thirtyDaysAgo)
                .Select(a => a.AttendanceDate)
                .ToListAsync();

            var visitedSet = rows.Select(d => d.Date).ToHashSet();

            var monthCount = rows.Count(d => d.Date >= startOfMonth.Date);
            var weekCount = rows.Count(d => d.Date >= startOfWeek);

            var streak = 0;
            for (int i = 0; i < 90; i++)
            {
                var day = now.Date.AddDays(-i);
                if (visitedSet.Contains(day)) streak++;
                else break;
            }

            DateTime? lastVisit = null;
            if (rows.Count > 0)
                lastVisit = rows.Max();

            var last30 = Enumerable.Range(0, 30)
                .Select(i => now.Date.AddDays(-i))
                .OrderBy(d => d)
                .Select(d => new MeAttendanceDayDto
                {
                    Date = d,
                    Visited = visitedSet.Contains(d)
                })
                .ToList();

            return new MeAttendanceSummaryDto
            {
                TotalThisMonth = monthCount,
                TotalThisWeek = weekCount,
                CurrentStreakDays = streak,
                LastVisitUtc = lastVisit,
                Last30Days = last30
            };
        }

        private async Task<MeBodyMetricSummaryDto?> GetLatestBodyMetricAsync(int userId)
        {
            var row = await _db.BodyMetricsLogs.AsNoTracking()
                .Where(b => b.UserId == userId && !b.IsDeleted)
                .OrderByDescending(b => b.MeasurementDate)
                .ThenByDescending(b => b.CreatedDate)
                .ThenByDescending(b => b.Id)
                .FirstOrDefaultAsync();

            if (row == null) return null;

            decimal? bmi = null;
            if (row.WeightKg is > 0 && row.HeightCm is > 0)
            {
                var meters = row.HeightCm.Value / 100m;
                bmi = Math.Round(row.WeightKg.Value / (meters * meters), 1);
            }

            return new MeBodyMetricSummaryDto
            {
                LoggedAt = row.MeasurementDate,
                Weight = row.WeightKg,
                Height = row.HeightCm,
                BodyFatPercent = row.BodyFatPct,
                MuscleMass = row.MuscleMassKg,
                Bmi = bmi
            };
        }

        private async Task<IReadOnlyList<MeUpcomingScheduleDto>> GetUpcomingScheduleAsync(int userId)
        {
            var rows = await _db.UserSchedules.AsNoTracking()
                .Where(s => s.UserId == userId && s.IsActive && !s.IsDeleted)
                .Take(8)
                .ToListAsync();

            if (rows.Count == 0) return Array.Empty<MeUpcomingScheduleDto>();

            var trainerIds = rows.Where(r => r.TrainerId.HasValue).Select(r => r.TrainerId!.Value).Distinct().ToList();
            var planIds = rows.Select(r => r.WorkoutPlanId).Distinct().ToList();

            var trainerMap = trainerIds.Count == 0
                ? new Dictionary<int, string>()
                : await _db.Trainers.AsNoTracking()
                    .Where(t => trainerIds.Contains(t.Id))
                    .Join(_db.Users.AsNoTracking(), t => t.UserId, u => u.Id, (t, u) => new { t.Id, Name = u.FirstName + " " + u.LastName })
                    .ToDictionaryAsync(x => x.Id, x => x.Name.Trim());

            var planMap = await _db.WorkoutPlans.AsNoTracking()
                .Where(p => planIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p.Name);

            return rows.Select(s => new MeUpcomingScheduleDto
            {
                Id = s.Id,
                Title = planMap.TryGetValue(s.WorkoutPlanId, out var planName) ? planName : "Workout",
                DayOfWeek = s.DayOfWeek.ToString(),
                StartTime = s.StartTime.ToString(@"hh\:mm"),
                EndTime = s.EndTime.ToString(@"hh\:mm"),
                TrainerName = s.TrainerId.HasValue && trainerMap.TryGetValue(s.TrainerId.Value, out var name) ? name : null
            }).ToList();
        }

        private async Task<IReadOnlyList<MeNotificationDto>> GetRecentNotificationsAsync(int userId)
        {
            var rows = await _db.Notifications.AsNoTracking()
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedDate)
                .Take(10)
                .ToListAsync();

            return rows.Select(MapNotification).ToList();
        }

        private async Task<MeProfileDto> BuildProfileDtoAsync(
            User user,
            string? email,
            CancellationToken cancellationToken = default)
        {
            var detail = await _db.UserDetails.AsNoTracking()
                .Where(d => d.UserId == user.Id && !d.IsDeleted)
                .OrderByDescending(d => d.MeasurementDate)
                .ThenByDescending(d => d.Id)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
            var branchName = user.HomeBranchId is int branchId
                ? await _db.Branches.AsNoTracking().Where(b => b.Id == branchId).Select(b => b.BranchName).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false)
                : null;
            return MapProfile(user, email, detail, branchName);
        }

        private static MeProfileDto MapProfile(User user, string? email, UserDetail? detail = null, string? homeBranchName = null)
        {
            decimal? heightCm = detail != null && detail.Height > 0 ? detail.Height : null;
            return new MeProfileDto
            {
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                FullName = $"{user.FirstName} {user.LastName}".Trim(),
                Email = email ?? string.Empty,
                Phone = user.Phone,
                Gender = user.Gender,
                DateOfBirth = user.DateOfBirth == default ? null : user.DateOfBirth,
                ProfilePictureUrl = user.ProfilePictureUrl,
                RegistrationDate = user.RegistrationDate,
                PreferredGymTime = user.PreferredGymTime,
                HomeBranchId = user.HomeBranchId,
                HomeBranchName = homeBranchName,
                TargetWeightKg = detail?.TargetWeight is > 0 ? detail.TargetWeight : null,
                AssignedGoalType = string.IsNullOrWhiteSpace(detail?.GoalType) ? null : detail!.GoalType,
                HeightCm = heightCm
            };
        }

        private static MeBodyMetricLogDto MapMetricLog(BodyMetricsLog row)
        {
            decimal? bmi = null;
            if (row.WeightKg is > 0 && row.HeightCm is > 0)
            {
                var meters = row.HeightCm.Value / 100m;
                bmi = Math.Round(row.WeightKg.Value / (meters * meters), 1);
            }

            return new MeBodyMetricLogDto
            {
                Id = row.Id,
                LoggedAt = row.MeasurementDate,
                Weight = row.WeightKg,
                Height = row.HeightCm,
                BodyFatPercent = row.BodyFatPct,
                MuscleMass = row.MuscleMassKg,
                Bmi = bmi,
                Notes = row.Notes,
                SkeletalMuscleMassKg = row.SkeletalMuscleMassKg,
                FatFreeMassKg = row.FatFreeMassKg,
                VisceralFatValue = row.VisceralFatValue,
                VisceralFatUnit = row.VisceralFatUnit,
                NeckCm = row.NeckCm,
                ShouldersCm = row.ShouldersCm,
                ChestCm = row.ChestCm,
                WaistCm = row.WaistCm,
                HipsCm = row.HipsCm,
                BicepsCm = row.BicepsCm,
                LeftBicepsCm = row.LeftBicepsCm,
                RightBicepsCm = row.RightBicepsCm,
                ForearmsCm = row.ForearmsCm,
                LeftForearmCm = row.LeftForearmCm,
                RightForearmCm = row.RightForearmCm,
                ThighsCm = row.ThighsCm,
                LeftThighCm = row.LeftThighCm,
                RightThighCm = row.RightThighCm,
                CalvesCm = row.CalvesCm,
                LeftCalfCm = row.LeftCalfCm,
                RightCalfCm = row.RightCalfCm,
                MeasurementSource = row.MeasurementSource,
                DeviceName = row.DeviceName,
                MeasurementNotes = row.MeasurementNotes,
                SourceRecordId = row.SourceRecordId,
                OriginalUnit = row.OriginalUnit,
                MeasurementType = row.MeasurementType,
                ImportedAt = row.ImportedAt,
            };
        }

        private static MeNotificationDto MapNotification(Notification n)
        {
            return new MeNotificationDto
            {
                Id = n.Id,
                Title = n.Title,
                Message = n.Message,
                CreatedAt = n.CreatedDate,
                IsRead = n.IsRead,
                Type = n.NotificationType
            };
        }

        private static MeInvoiceSummaryDto MapMeInvoice(MembershipPaymentDto payment)
        {
            return new MeInvoiceSummaryDto
            {
                MembershipPaymentId = payment.Id,
                PaymentNumber = payment.PaymentNumber,
                InvoiceNumber = payment.InvoiceNumber,
                InvoiceId = payment.InvoiceId,
                PlanName = payment.PlanName ?? "Membership",
                TotalAmount = payment.FinalBillAmount > 0 ? payment.FinalBillAmount : payment.TotalAmount,
                PaidAmount = payment.PaidAmount,
                PendingAmount = payment.PendingAmount,
                PaymentStatus = payment.PaymentStatus.ToString(),
                PaymentDate = payment.PaymentDate,
                NextDueDate = payment.NextDueDate,
                HasPdf = payment.InvoiceId.HasValue,
                Receipts = payment.Transactions
                    .Where(t => t.Status == MembershipPaymentTransactionStatus.Completed)
                    .Select(t => new MeInvoiceReceiptDto
                    {
                        TransactionId = t.Id,
                        ReceiptNumber = t.ReceiptNumber,
                        Amount = t.TransactionAmount,
                        PaidAt = t.TransactionDate,
                        Method = t.TransactionMethod.ToString(),
                        Status = t.Status.ToString(),
                    })
                    .OrderByDescending(r => r.PaidAt)
                    .ToList(),
            };
        }
    }
}
