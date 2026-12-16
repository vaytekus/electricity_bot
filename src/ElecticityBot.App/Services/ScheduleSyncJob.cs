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

        var byQueue = parsed
            .GroupBy(r => r.QueueId)
            .ToDictionary(g => g.Key, g => g.OrderBy(r => r.Date).ToList());

        var changedQueues = new HashSet<string>();

        foreach (var (queueId, results) in byQueue)
        {
            foreach (var result in results)
            {
                var changed = await ProcessQueueAsync(result, results.Count, ct);
                if (changed)
                    changedQueues.Add(queueId);
            }
        }

        foreach (var queueId in changedQueues)
        {
            await NotifyUsersAsync(queueId, byQueue[queueId], ct);
        }
    }

    private async Task<bool> ProcessQueueAsync(ParsedScheduleResult result, int totalDates, CancellationToken ct)
    {
        var intervalsJson = JsonSerializer.Serialize(result.Intervals);
        var hash = ComputeHash($"{intervalsJson}|dates:{totalDates}");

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
            return true;
        }

        if (existing.ScheduleHash != hash)
        {
            existing.ScheduleHash  = hash;
            existing.IntervalsJson = intervalsJson;
            existing.UpdatedAt     = DateTime.UtcNow;

            await scheduleRepo.UpdateAsync(existing, ct);
            logger.LogInformation("Schedule updated: queue {QueueId}, date {Date}", result.QueueId, result.Date);
            return true;
        }

        return false;
    }

    private async Task NotifyUsersAsync(
        string queueId,
        List<ParsedScheduleResult> results,
        CancellationToken ct)
    {
        var users = await userRepo.GetActiveByQueueIdAsync(queueId, ct);
        if (users.Count == 0) return;

        var message = BuildMessage(queueId, results);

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

    private static string BuildMessage(string queueId, List<ParsedScheduleResult> results)
    {
        var kyivTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Kiev"));
        var today = DateOnly.FromDateTime(kyivTime);

        var sb = new StringBuilder();

        foreach (var result in results)
        {
            var label = result.Date == today
                ? "сьогодні"
                : result.Date == today.AddDays(1) ? "завтра" : $"{result.Date:dd.MM.yyyy}";

            sb.AppendLine($"📋 Розклад на {label} ({result.Date:dd.MM}) для черги {queueId}:");
            sb.AppendLine();

            if (result.Intervals.Count == 0)
            {
                sb.AppendLine("✅ Відключень немає");
            }
            else
            {
                foreach (var interval in result.Intervals)
                {
                    var end = interval.End == TimeOnly.MinValue ? "00:00" : interval.End.ToString("HH:mm");
                    sb.AppendLine($"🔴 {interval.Start:HH:mm} – {end}");
                }
            }

            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }
}
