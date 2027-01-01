namespace GymManagement.Core.Services;

public interface ITransformationReportService
{
    Task<byte[]> GeneratePdfAsync(int userId, bool includePhotos, int utcOffsetMinutes, CancellationToken ct = default);
}
