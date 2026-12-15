using System.Net;
using ElecticityBot.App.Telegram;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Telegram.Bot.Types;

namespace ElecticityBot.App.Functions;

public class TelegramWebhookFunction(BotHandler botHandler, ILogger<TelegramWebhookFunction> logger)
{
    [Function("TelegramWebhook")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "webhook")] HttpRequestData req,
        CancellationToken ct)
    {
        Update? update;

        try
        {
            update = await req.ReadFromJsonAsync<Update>(ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to deserialize Telegram update");
            return req.CreateResponse(HttpStatusCode.BadRequest);
        }

        if (update is null)
            return req.CreateResponse(HttpStatusCode.BadRequest);

        await botHandler.HandleUpdateAsync(update, ct);

        return req.CreateResponse(HttpStatusCode.OK);
    }
}
