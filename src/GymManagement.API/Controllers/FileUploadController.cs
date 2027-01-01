using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GymManagement.API.Attributes;
using GymManagement.API.Services;
using GymManagement.Core.Authorization;
using GymManagement.Core.Services;
using GymManagement.Infrastructure.Data;

namespace GymManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FileUploadController : ControllerBase
    {
        private readonly ILogger<FileUploadController> _logger;
        private readonly WebRootImageStorage _storage;
        private readonly IProgressPhotoStorage _progressPhotos;
        private readonly IMemberSensitiveAccessService _access;
        private readonly ApplicationDbContext _db;
        private const long ProfileMaxBytes = 5 * 1024 * 1024;
        private const long BodyImageMaxBytes = 10 * 1024 * 1024;

        public FileUploadController(
            WebRootImageStorage storage,
            IProgressPhotoStorage progressPhotos,
            IMemberSensitiveAccessService access,
            ApplicationDbContext db,
            ILogger<FileUploadController> logger)
        {
            _storage = storage;
            _progressPhotos = progressPhotos;
            _access = access;
            _db = db;
            _logger = logger;
        }

        [HttpPost("profile/user/{userId}")]
        [HasPermission(PermissionCodes.UsersAccess)]
        public async Task<ActionResult<string>> UploadUserProfileImage(int userId, IFormFile file, CancellationToken cancellationToken = default)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded. Use multipart form field named 'file'.");

            try
            {
                var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
                if (user == null) return NotFound();

                var prefix = $"user_{userId}_";
                var (imageUrl, _) = await _storage.SaveAsync(
                    file,
                    Path.Combine("uploads", "profiles", "users").Replace('\\', '/'),
                    ProfileMaxBytes,
                    prefixToCleanup: prefix,
                    namePrefix: prefix,
                    previousManagedImageUrl: user.ProfilePictureUrl,
                    cancellationToken: cancellationToken);
                return Ok(new { imageUrl });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading user profile image for user {UserId}", userId);
                return StatusCode(500, "Error uploading file");
            }
        }

        [HttpPost("profile/trainer/{trainerId}")]
        [HasPermission(PermissionCodes.TrainerAccess)]
        public async Task<ActionResult<string>> UploadTrainerProfileImage(int trainerId, IFormFile file, CancellationToken cancellationToken = default)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded. Use multipart form field named 'file'.");

            try
            {
                var trainer = await _db.Trainers.AsNoTracking().FirstOrDefaultAsync(t => t.Id == trainerId, cancellationToken);
                if (trainer == null) return NotFound();

                var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == trainer.UserId, cancellationToken);
                var previous = trainer.ProfilePicture ?? user?.ProfilePictureUrl;
                var prefix = $"trainer_{trainerId}_";

                var (imageUrl, _) = await _storage.SaveAsync(
                    file,
                    Path.Combine("uploads", "profiles", "trainers").Replace('\\', '/'),
                    ProfileMaxBytes,
                    prefixToCleanup: prefix,
                    namePrefix: prefix,
                    previousManagedImageUrl: previous,
                    cancellationToken: cancellationToken);
                return Ok(new { imageUrl });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading trainer profile image");
                return StatusCode(500, "Error uploading file");
            }
        }

        [HttpPost("body/user/{userId}")]
        [HasAnyPermission(PermissionCodes.UsersAccess, PermissionCodes.TrainerAccess)]
        public async Task<ActionResult<string>> UploadUserBodyImage(int userId, IFormFile file, [FromForm] string imageType = "FullBody", [FromForm] string? notes = null, CancellationToken cancellationToken = default)
        {
            if (!await _access.CanAccessMemberAsync(userId, cancellationToken))
                return Forbid();
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded. Use multipart form field named 'file'.");

            try
            {
                var sanitizedType = SanitizeSegment(imageType);
                await using var stream = file.OpenReadStream();
                var imageUrl = await _progressPhotos.SaveAsync(
                    stream,
                    file.FileName,
                    file.ContentType,
                    file.Length,
                    userId,
                    BodyImageMaxBytes,
                    cancellationToken);
                return Ok(new { imageUrl, imageType, notes });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception)
            {
                _logger.LogError("Error uploading a progress photo for user {UserId}", userId);
                return StatusCode(500, "Error uploading file");
            }
        }

        /// <summary>
        /// Upload an image for a body part or body muscle. Saves to wwwroot/uploads/body-parts.
        /// </summary>
        [HttpPost("body-part/{bodyPartId}")]
        [HasPermission(PermissionCodes.TrainerAccess)]
        public async Task<ActionResult<string>> UploadBodyPartImage(int bodyPartId, IFormFile file, CancellationToken cancellationToken = default)
        {
            try
            {
                var (imageUrl, _) = await _storage.SaveAsync(
                    file,
                    "uploads/body-parts",
                    ProfileMaxBytes,
                    prefixToCleanup: $"bodypart_{bodyPartId}_",
                    cancellationToken: cancellationToken);
                return Ok(new { imageUrl });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading body part image");
                return StatusCode(500, "Error uploading file");
            }
        }

        [HttpPost("body-part-muscle/{bodyPartMuscleId}")]
        [HasPermission(PermissionCodes.TrainerAccess)]
        public async Task<ActionResult<string>> UploadBodyPartMuscleImage(int bodyPartMuscleId, IFormFile file, CancellationToken cancellationToken = default)
        {
            try
            {
                var (imageUrl, _) = await _storage.SaveAsync(
                    file,
                    "uploads/body-parts",
                    ProfileMaxBytes,
                    prefixToCleanup: $"muscle_{bodyPartMuscleId}_",
                    cancellationToken: cancellationToken);
                return Ok(new { imageUrl });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading body part muscle image");
                return StatusCode(500, "Error uploading file");
            }
        }

        private static string SanitizeSegment(string value)
        {
            var chars = value
                .Where(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '-')
                .ToArray();
            return chars.Length == 0 ? "file" : new string(chars);
        }
    }
}
