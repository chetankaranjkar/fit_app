using GymManagement.Core.Privacy;

namespace GymManagement.API.Middleware;

/// <summary>Blocks public static access to progress photos and the private media folder.</summary>
public sealed class PrivateProgressPhotoStaticFileMiddleware
{
    private readonly RequestDelegate _next;

    public PrivateProgressPhotoStaticFileMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (ProgressPhotoPathRules.IsSensitiveStaticRequest(context.Request.Path.Value))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        await _next(context);
    }
}
