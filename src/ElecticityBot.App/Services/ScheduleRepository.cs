using ElecticityBot.App.Common.Interfaces;
using ElecticityBot.App.Data;
using ElecticityBot.App.Domain;
using Microsoft.EntityFrameworkCore;

namespace ElecticityBot.App.Services;

public class ScheduleRepository(AppDbContext db) : IScheduleRepository
{
    public async Task<Schedule?> GetByQueueAndDateAsync(string queueId, DateOnly date, CancellationToken ct)
    {
        return await db.Schedules
            .FirstOrDefaultAsync(s => s.QueueId == queueId && s.Date == date, ct);
    }

    public async Task<IReadOnlyList<string>> GetAllQueueIdsAsync(CancellationToken ct)
    {
        return await db.Schedules
            .AsNoTracking()
            .Select(s => s.QueueId)
            .Distinct()
            .ToListAsync(ct);
    }

    public async Task AddAsync(Schedule schedule, CancellationToken ct)
    {
        await db.Schedules.AddAsync(schedule, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Schedule schedule, CancellationToken ct)
    {
        db.Schedules.Update(schedule);
        await db.SaveChangesAsync(ct);
    }

}
