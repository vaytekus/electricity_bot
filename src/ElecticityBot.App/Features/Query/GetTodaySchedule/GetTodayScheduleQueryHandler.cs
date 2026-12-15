using System.Text.Json;
using ElecticityBot.App.Common.Interfaces;
using ElecticityBot.App.Common.Models;

namespace ElecticityBot.App.Features.Query.GetTodaySchedule;

public class GetTodayScheduleQueryHandler(
    IUserRepository userRepo,
    IScheduleRepository scheduleRepo) : IQueryHandler<GetTodayScheduleQuery, GetTodayScheduleResult>
{
    public async Task<Result<GetTodayScheduleResult>> HandleAsync(GetTodayScheduleQuery query, CancellationToken ct)
    {
        var user = await userRepo.GetByChatIdAsync(query.ChatId, ct);

        if (user is null || !user.IsActive || string.IsNullOrEmpty(user.QueueId))
            return Result<GetTodayScheduleResult>.Failure("Спочатку обери чергу через /start");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var schedule = await scheduleRepo.GetByQueueAndDateAsync(user.QueueId, today, ct);

        if (schedule is null)
            return Result<GetTodayScheduleResult>.Failure("Розклад на сьогодні ще не завантажено.");

        var intervals = JsonSerializer.Deserialize<List<OutageInterval>>(schedule.IntervalsJson)
            ?? [];

        return Result<GetTodayScheduleResult>.Success(
            new GetTodayScheduleResult(user.QueueId, today, intervals));
    }
}
