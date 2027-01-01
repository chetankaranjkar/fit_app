using GymManagement.Core.Privacy;
using GymManagement.Core.Services;
using GymManagement.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.API.Controllers;

[ApiController]
[Route("api/media/progress-photos")]
public sealed class ProgressPhotoMediaController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IProgressPhotoStorage _storage;
    private readonly IMemberSensitiveAccessService _access;
    private readonly IConfiguration _configuration;

    public ProgressPhotoMediaController(
        ApplicationDbContext db,
        IProgressPhotoStorage storage,
        IMemberSensitiveAccessService access,
        IConfiguration configuration)
    {
        _db = db;
        _storage = storage;
        _access = access;
        _configuration = configuration;
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(
        int id,
        [FromQuery] long? exp,
        [FromQuery] string? sig,
        CancellationToken cancellationToken)
    {
        var photo = await _db.UserBodyImages.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            .ConfigureAwait(false);
        if (photo == null)
            return NotFound();

        var secret = _configuration["Jwt:Key"] ?? string.Empty;
        var signedOk = exp is long expires
                       && ProgressPhotoSignedUrl.TryValidate(id, expires, sig, secret, DateTimeOffset.UtcNow);

        if (!signedOk)
        {
            if (User.Identity?.IsAuthenticated != true)
                return Unauthorized();
            if (!await _access.CanAccessProgressPhotoAsync(id, cancellationToken).ConfigureAwait(false))
                return Forbid();
        }

        var opened = await _storage.OpenReadAsync(photo.ImageUrl, cancellationToken).ConfigureAwait(false);
        if (opened == null)
            return NotFound();

        Response.Headers.CacheControl = "private, no-store";
        return File(opened.Value.Stream, opened.Value.ContentType);
    }
}
