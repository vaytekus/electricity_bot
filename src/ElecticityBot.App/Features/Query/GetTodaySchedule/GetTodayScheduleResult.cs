using ElecticityBot.App.Common.Models;

namespace ElecticityBot.App.Features.Query.GetTodaySchedule;

public record DaySchedule(DateOnly Date, IReadOnlyList<OutageInterval> Intervals);

public record GetTodayScheduleResult(
    string QueueId,
    IReadOnlyList<DaySchedule> Days);
