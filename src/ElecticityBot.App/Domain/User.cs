namespace ElecticityBot.App.Domain;

public class User
{
    public int Id { get; set; }
    public long TelegramChatId { get; set; }
    public string? QueueId { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

}
