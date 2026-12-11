using ElecticityBot.App.Common.Interfaces;
using ElecticityBot.App.Data;
using ElecticityBot.App.Domain;
using Microsoft.EntityFrameworkCore;

namespace ElecticityBot.App.Services;

public class UserRepository(AppDbContext db) : IUserRepository
{
    public async Task<User?> GetByChatIdAsync(long chatId, CancellationToken ct)
    {
        return await db.Users
            .FirstOrDefaultAsync(u => u.TelegramChatId == chatId, ct);
    }

    public async Task<IReadOnlyList<User>> GetActiveByQueueIdAsync(string queueId, CancellationToken ct)
    {
        return await db.Users
            .AsNoTracking()
            .Where(u => u.QueueId == queueId && u.IsActive)
            .ToListAsync<User>(ct);
    }

    public async Task AddAsync(User user, CancellationToken ct)
    {
        await db.Users.AddAsync(user, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(User user, CancellationToken ct)
    {
        db.Users.Update(user);
        await db.SaveChangesAsync(ct);
    }
}
