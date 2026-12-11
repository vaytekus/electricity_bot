using ElecticityBot.App.Domain;

namespace ElecticityBot.App.Common.Interfaces;

public interface IScheduleRepository
{
    Task<Schedule?> GetByQueueAndDateAsync(string queueId, DateOnly date, CancellationToken ct);
    Task<IReadOnlyList<string>> GetAllQueueIdsAsync(CancellationToken ct);
    Task AddAsync(Schedule schedule, CancellationToken ct);
    Task UpdateAsync(Schedule schedule, CancellationToken ct);
}
