namespace ElecticityBot.App.Domain;

public class Schedule
{
    public int Id { get; set; }
    public string QueueId { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public string ScheduleHash { get; set; } = string.Empty;
    public string IntervalsJson { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}
