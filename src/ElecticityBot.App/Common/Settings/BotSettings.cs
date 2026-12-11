namespace ElecticityBot.App.Common.Settings;

public class BotSettings
{
    public const string SectionName = "Bot";
    public string Token { get; init; } = string.Empty;
    public string WebhookUrl { get; init; } = string.Empty;
}
