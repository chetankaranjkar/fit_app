using GymManagement.Core.DTOs;

namespace GymManagement.Core.Services
{
    /// <summary>
    /// Body metrics history only. Latest snapshot is in UserDetails (via Users API).
    /// </summary>
    public interface IBodyMetricsService
    {
        Task<IEnumerable<BodyMetricsLogDto>> GetBodyMetricsLogsByUserIdAsync(int userId, DateTime? from = null, DateTime? to = null, int? take = null);
        Task<BodyMetricsLogPageDto> GetBodyMetricsLogsPageAsync(int userId, DateTime? from, DateTime? to, int page, int pageSize);
        Task<BodyMetricsLogDto?> GetLatestBodyMetricsByUserIdAsync(int userId);
        Task<BodyMetricsLogDto?> GetCurrentBodyMetricsByUserIdAsync(int userId);
        Task<BodyMetricsLogDto?> GetBodyMetricsLogByIdAsync(int id);
        Task<BodyMetricsLogDto> CreateBodyMetricsLogAsync(CreateBodyMetricsLogDto dto, int? recordedByUserId = null);
        Task<BodyMetricsLogDto?> UpdateBodyMetricsLogAsync(int id, UpdateBodyMetricsLogDto dto, string? changedByUser);
        Task<bool> DeleteBodyMetricsLogAsync(int id, string? changedByUser);
    }
}
