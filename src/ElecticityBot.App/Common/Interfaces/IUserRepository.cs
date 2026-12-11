using ElecticityBot.App.Domain;

namespace ElecticityBot.App.Common.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByChatIdAsync(long chatId, CancellationToken ct);
    Task<IReadOnlyList<User>> GetActiveByQueueIdAsync(string queueId, CancellationToken ct);
    Task AddAsync(User user, CancellationToken ct);
    Task UpdateAsync(User user, CancellationToken ct);
}
