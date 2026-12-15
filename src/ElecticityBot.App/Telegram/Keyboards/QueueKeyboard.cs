using Telegram.Bot.Types.ReplyMarkups;

namespace ElecticityBot.App.Telegram.Keyboards;

public static class QueueKeyboard
{
    private static readonly string[] Queues = ["1.1", "1.2", "2.1", "2.2", "3.1", "3.2", "4.1", "4.2", "5.1", "5.2", "6.1", "6.2"];

    public static InlineKeyboardMarkup Build()
    {
        var rows = Queues
            .Chunk(2)
            .Select(pair =>
                pair.Select(q => InlineKeyboardButton.WithCallbackData(q, $"queue:{q}")));

        return new InlineKeyboardMarkup(rows);
    }
}