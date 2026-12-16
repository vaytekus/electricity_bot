using System.Text;
using ElecticityBot.App.Common.Interfaces;
using ElecticityBot.App.Common.Models;
using ElecticityBot.App.Features.Command.RegisterUser;
using ElecticityBot.App.Features.Command.SelectQueue;
using ElecticityBot.App.Features.Command.Unsubscribe;
using ElecticityBot.App.Features.Query.GetTodaySchedule;
using ElecticityBot.App.Telegram.Keyboards;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace ElecticityBot.App.Telegram;

public class BotHandler(
      ITelegramBotClient bot,
      ICommandHandler<RegisterUserCommand> registerHandler,
      ICommandHandler<SelectQueueCommand> selectQueueHandler,
      ICommandHandler<UnsubscribeCommand> unsubscribeHandler,
      IQueryHandler<GetTodayScheduleQuery, GetTodayScheduleResult> scheduleHandler,
      ILogger<BotHandler> logger)
{
    public async Task HandleUpdateAsync(Update update, CancellationToken ct)
    {
      var task = update.Type switch
      {
          UpdateType.Message       => HandleMessageAsync(update.Message!, ct),
          UpdateType.CallbackQuery => HandleCallbackAsync(update.CallbackQuery!, ct),
          _                        => Task.CompletedTask
      };

      await task;
    }

    private async Task HandleMessageAsync(Message message, CancellationToken ct)
    {
      if (message.Text is null) return;

      var chatId = message.Chat.Id;
      var text   = message.Text.Trim();

      if (text.StartsWith("/start"))
      {
          var result = await registerHandler.HandleAsync(new RegisterUserCommand(chatId), ct);

          if (result.IsFailure)
          {
              logger.LogWarning("Register failed for {ChatId}: {Error}", chatId, result.Error);
              await bot.SendMessage(chatId, "Щось пішло не так. Спробуй пізніше.", cancellationToken: ct);
              return;
          }

          await bot.SendMessage(
              chatId,
              "Привіт! Обери свою чергу відключень:",
              replyMarkup: QueueKeyboard.Build(),
              cancellationToken: ct);
      }
      else if (text.StartsWith("/stop"))
      {
          var result = await unsubscribeHandler.HandleAsync(new UnsubscribeCommand(chatId), ct);

          var reply = result.IsSuccess
              ? "Підписку скасовано. Щоб підписатись знову — /start"
              : "Підписку не знайдено.";

          await bot.SendMessage(chatId, reply, cancellationToken: ct);
      }
      else if (text.StartsWith("/queue"))
      {
          await bot.SendMessage(
              chatId,
              "Обери чергу:",
              replyMarkup: QueueKeyboard.Build(),
              cancellationToken: ct);
      }
      else if (text.StartsWith("/schedule"))
      {
          var result = await scheduleHandler.HandleAsync(new GetTodayScheduleQuery(chatId), ct);

          if (result.IsFailure)
          {
              await bot.SendMessage(chatId, result.Error, cancellationToken: ct);
              return;
          }

          await bot.SendMessage(chatId, BuildScheduleMessage(result.Value), cancellationToken: ct);
      }
    }

    private static string BuildScheduleMessage(GetTodayScheduleResult schedule)
    {
        var kyivTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Kiev"));
        var today = DateOnly.FromDateTime(kyivTime);

        var sb = new StringBuilder();

        foreach (var day in schedule.Days)
        {
            var label = day.Date == today ? "сьогодні" : day.Date == today.AddDays(1) ? "завтра" : $"{day.Date:dd.MM.yyyy}";
            sb.AppendLine($"📋 Розклад на {label} ({day.Date:dd.MM}) для черги {schedule.QueueId}:");
            sb.AppendLine();

            if (day.Intervals.Count == 0)
            {
                sb.AppendLine("✅ Відключень немає");
            }
            else
            {
                foreach (var interval in day.Intervals)
                {
                    var end = interval.End == TimeOnly.MinValue ? "00:00" : interval.End.ToString("HH:mm");
                    sb.AppendLine($"🔴 {interval.Start:HH:mm} – {end}");
                }
            }

            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }

    private async Task HandleCallbackAsync(CallbackQuery callback, CancellationToken ct)
    {
        await bot.AnswerCallbackQuery(callback.Id, cancellationToken: ct);

        var chatId = callback.Message?.Chat.Id;
        if (chatId is null || callback.Data is null) return;

        if (!callback.Data.StartsWith("queue:")) return;

        var queueId = callback.Data["queue:".Length..];

        var result = await selectQueueHandler.HandleAsync(
          new SelectQueueCommand(chatId.Value, queueId), ct);

        if (result.IsFailure)
        {
            await bot.SendMessage(chatId.Value, $"❌ {result.Error}", cancellationToken: ct);
            return;
        }

        await bot.SendMessage(chatId.Value,
            $"✅ Черга {queueId} збережена. Ти будеш отримувати сповіщення про зміни розкладу.",
            cancellationToken: ct);

        var schedule = await scheduleHandler.HandleAsync(
            new GetTodayScheduleQuery(chatId.Value), ct);

        if (schedule.IsSuccess)
            await bot.SendMessage(chatId.Value, BuildScheduleMessage(schedule.Value), cancellationToken: ct);
    }
}