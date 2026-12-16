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

        var kyivTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Kiev"));
        var today = DateOnly.FromDateTime(kyivTime);
        var tomorrow = today.AddDays(1);

        var days = new List<DaySchedule>();

        var todaySchedule = await scheduleRepo.GetByQueueAndDateAsync(user.QueueId, today, ct);
        if (todaySchedule is null)
            return Result<GetTodayScheduleResult>.Failure("Розклад на сьогодні ще не завантажено.");

        days.Add(new DaySchedule(today,
            JsonSerializer.Deserialize<List<OutageInterval>>(todaySchedule.IntervalsJson) ?? []));

        var tomorrowSchedule = await scheduleRepo.GetByQueueAndDateAsync(user.QueueId, tomorrow, ct);
        if (tomorrowSchedule is not null)
        {
            days.Add(new DaySchedule(tomorrow,
                JsonSerializer.Deserialize<List<OutageInterval>>(tomorrowSchedule.IntervalsJson) ?? []));
        }

        return Result<GetTodayScheduleResult>.Success(
            new GetTodayScheduleResult(user.QueueId, days));
    }
}
