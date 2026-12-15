using ElecticityBot.App.Common.Models;

namespace ElecticityBot.App.Features.Query.GetTodaySchedule;

public record GetTodayScheduleResult(
    string QueueId,
    DateOnly Date,
    IReadOnlyList<OutageInterval> Intervals);
