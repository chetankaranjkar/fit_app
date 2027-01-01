namespace GymManagement.Core.Services;

public interface ITransformationReminderService
{
    Task<int> CreateDueRemindersAsync(CancellationToken cancellationToken = default);
}
