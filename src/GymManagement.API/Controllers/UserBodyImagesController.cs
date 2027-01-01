using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GymManagement.API.Attributes;
using GymManagement.Core.Authorization;
using GymManagement.Core.DTOs;
using GymManagement.Core.Services;
using GymManagement.Domain.Entities;
using System.Security.Claims;

namespace GymManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [HasAnyPermission(PermissionCodes.UsersAccess, PermissionCodes.TrainerAccess)]
    public class UserBodyImagesController : ControllerBase
    {
        private readonly IUserBodyImageService _userBodyImageService;
        private readonly IMemberSensitiveAccessService _access;
        private readonly IProgressPhotoUrlSigner _signer;
        private readonly IProgressPhotoStorage _storage;

        public UserBodyImagesController(
            IUserBodyImageService userBodyImageService,
            IMemberSensitiveAccessService access,
            IProgressPhotoUrlSigner signer,
            IProgressPhotoStorage storage)
        {
            _userBodyImageService = userBodyImageService;
            _access = access;
            _signer = signer;
            _storage = storage;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserBodyImageDto>>> GetAllUserBodyImages(CancellationToken cancellationToken)
        {
            var images = (await _userBodyImageService.GetAllUserBodyImagesAsync()).ToList();
            var allowed = new List<UserBodyImageDto>();
            foreach (var image in images)
            {
                if (await _access.CanAccessMemberAsync(image.UserId, cancellationToken))
                    allowed.Add(image);
            }
            _signer.ApplySignedUrls(allowed);
            return Ok(allowed);
        }

        [HttpGet("user/{userId}")]
        public async Task<ActionResult<IEnumerable<UserBodyImageDto>>> GetUserBodyImagesByUserId(int userId, CancellationToken cancellationToken)
        {
            if (!await _access.CanAccessMemberAsync(userId, cancellationToken))
                return Forbid();
            var images = (await _userBodyImageService.GetUserBodyImagesByUserIdAsync(userId)).ToList();
            _signer.ApplySignedUrls(images);
            return Ok(images);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<UserBodyImageDto>> GetUserBodyImage(int id, CancellationToken cancellationToken)
        {
            var image = await _userBodyImageService.GetUserBodyImageByIdAsync(id);
            if (image == null)
                return NotFound();
            if (!await _access.CanAccessMemberAsync(image.UserId, cancellationToken))
                return Forbid();
            _signer.ApplySignedUrls(new[] { image });
            return Ok(image);
        }

        [HttpPost]
        public async Task<ActionResult<UserBodyImageDto>> CreateUserBodyImage(CreateUserBodyImageDto createDto, CancellationToken cancellationToken)
        {
            if (!await _access.CanAccessMemberAsync(createDto.UserId, cancellationToken))
                return Forbid();

            var userIdClaim = User.FindFirst("uid")?.Value;
            var roleClaim = User.FindFirst("role")?.Value;

            int? uploadedById = null;
            string? uploadedByType = null;

            if (int.TryParse(userIdClaim, out var userId))
            {
                uploadedById = userId;
                uploadedByType = roleClaim == "Admin" ? "Admin" : (roleClaim == "Instructor" ? "Instructor" : null);
            }

            var requestedUrl = createDto.ImageUrl;
            try
            {
                var image = await _userBodyImageService.CreateUserBodyImageAsync(createDto, uploadedById, uploadedByType);
                if (!string.IsNullOrWhiteSpace(requestedUrl)
                    && !string.Equals(image.ImageUrl, requestedUrl, StringComparison.Ordinal))
                {
                    _storage.TryDelete(requestedUrl);
                }
                _signer.ApplySignedUrls(new[] { image });
                return CreatedAtAction(nameof(GetUserBodyImage), new { id = image.Id }, image);
            }
            catch (InvalidOperationException ex)
            {
                if (!string.IsNullOrWhiteSpace(requestedUrl))
                    _storage.TryDelete(requestedUrl);
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<UserBodyImageDto>> UpdateUserBodyImage(int id, UpdateUserBodyImageDto updateDto, CancellationToken cancellationToken)
        {
            var existing = await _userBodyImageService.GetUserBodyImageByIdAsync(id);
            if (existing == null)
                return NotFound();
            if (!await _access.CanAccessMemberAsync(existing.UserId, cancellationToken))
                return Forbid();

            var image = await _userBodyImageService.UpdateUserBodyImageAsync(id, updateDto);
            if (image == null)
                return NotFound();
            _signer.ApplySignedUrls(new[] { image });
            return Ok(image);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUserBodyImage(int id, CancellationToken cancellationToken)
        {
            var existing = await _userBodyImageService.GetUserBodyImageByIdAsync(id);
            if (existing == null)
                return NotFound();
            if (!await _access.CanAccessMemberAsync(existing.UserId, cancellationToken))
                return Forbid();

            var result = await _userBodyImageService.DeleteUserBodyImageAsync(id);
            if (!result)
                return NotFound();
            return NoContent();
        }
    }
}
