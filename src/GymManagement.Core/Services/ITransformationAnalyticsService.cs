using GymManagement.Core.DTOs;

namespace GymManagement.Core.Services;

public interface ITransformationAnalyticsService
{
    Task<TransformationAnalyticsDto> GetAsync(int utcOffsetMinutes, CancellationToken ct = default);
}
