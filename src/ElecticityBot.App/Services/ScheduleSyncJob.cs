using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ElecticityBot.App.Common.Interfaces;
using ElecticityBot.App.Common.Models;
using ElecticityBot.App.Common.Settings;
using ElecticityBot.App.Domain;
using Microsoft.Extensions.Options;
using Telegram.Bot;

namespace ElecticityBot.App.Services;

public class ScheduleSyncJob(
    IHttpClientFactory httpClientFactory,
    IScheduleParserService parser,
    IOptions<SiteSettings> siteSettings,
    ITelegramBotClient botClient,
    IScheduleRepository scheduleRepo,
    IUserRepository userRepo,
    ILogger<ScheduleSyncJob> logger)
{
    public async Task SyncAsync(CancellationToken ct)
    {
        var client = httpClientFactory.CreateClient("SiteParser");
        var bytes = await client.GetByteArrayAsync(siteSettings.Value.BaseUrl, ct);

        var parsed = await parser.ParseAsync(bytes, ct);

        if (parsed.Count == 0)
        {
            logger.LogWarning("Parser returned no results — site structure may have changed");
            return;
        }

        foreach (var result in parsed)
        {
            await ProcessQueueAsync(result, ct);
        }
    }

    private async Task ProcessQueueAsync(ParsedScheduleResult result, CancellationToken ct)
    {
        var intervalsJson = JsonSerializer.Serialize(result.Intervals);
        var hash = ComputeHash(intervalsJson);

        var existing = await scheduleRepo.GetByQueueAndDateAsync(result.QueueId, result.Date, ct);

        if (existing is null)
        {
            var schedule = new Schedule
            {
                QueueId       = result.QueueId,
                Date          = result.Date,
                ScheduleHash  = hash,
                IntervalsJson = intervalsJson,
                UpdatedAt     = DateTime.UtcNow
            };

            await scheduleRepo.AddAsync(schedule, ct);
            logger.LogInformation("New schedule saved: queue {QueueId}, date {Date}", result.QueueId, result.Date);

            await NotifyUsersAsync(result.QueueId, result.Intervals, ct);
        }
        else if (existing.ScheduleHash != hash)
        {
            existing.ScheduleHash  = hash;
            existing.IntervalsJson = intervalsJson;
            existing.UpdatedAt     = DateTime.UtcNow;

            await scheduleRepo.UpdateAsync(existing, ct);
            logger.LogInformation("Schedule updated: queue {QueueId}, date {Date}", result.QueueId, result.Date);

            await NotifyUsersAsync(result.QueueId, result.Intervals, ct);
        }
    }

    private async Task NotifyUsersAsync(
        string queueId,
        IReadOnlyList<OutageInterval> intervals,
        CancellationToken ct)
    {
        var users = await userRepo.GetActiveByQueueIdAsync(queueId, ct);
        if (users.Count == 0) return;

        var message = BuildMessage(queueId, intervals);

        foreach (var user in users)
        {
            try
            {
                await botClient.SendMessage(user.TelegramChatId, message, cancellationToken: ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to notify user {ChatId}", user.TelegramChatId);
            }
        }
    }

    private static string ComputeHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }

    private static string BuildMessage(string queueId, IReadOnlyList<OutageInterval> intervals)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"📋 Оновлено розклад для черги {queueId}:");
        sb.AppendLine();

        if (intervals.Count == 0)
        {
            sb.Append("✅ Відключень немає");
        }
        else
        {
            foreach (var interval in intervals)
            {
                var end = interval.End == TimeOnly.MinValue ? "00:00" : interval.End.ToString("HH:mm");
                sb.AppendLine($"🔴 {interval.Start:HH:mm} – {end}");
            }
        }

        return sb.ToString().TrimEnd();
    }
}
