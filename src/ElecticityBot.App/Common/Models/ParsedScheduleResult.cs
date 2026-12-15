namespace ElecticityBot.App.Common.Models;

public record ParsedScheduleResult(
    string QueueId,
    DateOnly Date,
    IReadOnlyList<OutageInterval> Intervals);
