# Electricity Schedule Bot

A Telegram bot that tracks electricity outage schedules from [ztoe.com.ua](https://www.ztoe.com.ua/unhooking-search.php) and notifies subscribers when the schedule changes.

## Features

- Hourly sync of outage schedules from ztoe.com.ua (runs at :10 past every hour)
- Instant Telegram notifications when a schedule is updated
- `/schedule` command to view today's outage intervals on demand
- Per-user queue subscription (users choose their outage group)

## Commands

| Command | Description |
|---------|-------------|
| `/start` | Register and choose your outage queue |
| `/schedule` | Show today's outage schedule |
| `/queue` | Change your outage queue |
| `/stop` | Unsubscribe from notifications |

## Tech Stack

- **.NET 10** — Azure Functions v4 isolated worker
- **Azure Functions** — Windows Consumption Plan (free tier)
- **PostgreSQL** — Neon serverless (free tier)
- **AngleSharp** — HTML parsing with windows-1251 encoding support
- **EF Core 10** + **Npgsql** — database access
- **Telegram.Bot** — Telegram Bot API client
- **Serilog** — structured logging
- **FluentValidation** + **Scrutor** — validation decorators
- **Polly** — HTTP resilience (retries, timeouts)

## Architecture

Vertical Slices with CQRS (no MediatR):

```
Features/
  Command/
    RegisterUser/     — /start
    SelectQueue/      — inline keyboard callback
    Unsubscribe/      — /stop
  Query/
    GetTodaySchedule/ — /schedule
Services/
  ScheduleSyncJob     — fetches site, parses HTML, diffs hash, notifies users
  ScheduleParserService — AngleSharp HTML parser
Functions/
  TelegramWebhookFunction — HTTP trigger (POST /api/webhook)
  ScheduleSyncFunction    — Timer trigger (0 10 * * * *)
```

## Local Development

**Prerequisites:** .NET 10 SDK, Azure Functions Core Tools v4, Azurite

```bash
# Start Azurite (required for Timer trigger)
azurite --location /tmp/azurite

# Run the function app
cd src/ElecticityBot.App
func start
```

Configure `local.settings.json`:

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "Bot__Token": "<your-bot-token>",
    "Bot__WebhookUrl": "",
    "Site__BaseUrl": "https://www.ztoe.com.ua/unhooking-search.php"
  },
  "ConnectionStrings": {
    "DefaultConnection": "<your-postgresql-connection-string>"
  }
}
```

Trigger a manual sync:
```bash
curl -X POST http://localhost:7071/admin/functions/ScheduleSync \
  -H "Content-Type: application/json" -d '{}'
```

## Deployment

Build and deploy as self-contained win-x64:

```bash
dotnet publish -c Release -r win-x64 --self-contained true
cd bin/Release/net10.0/win-x64/publish
zip -r deploy.zip .
az functionapp deployment source config-zip \
  --name <app-name> \
  --resource-group <resource-group> \
  --src deploy.zip
```

Set webhook after deploy:
```bash
curl "https://api.telegram.org/bot<TOKEN>/setWebhook?url=https://<app>.azurewebsites.net/api/webhook"
```

## Azure App Settings

| Key | Description |
|-----|-------------|
| `Bot__Token` | Telegram bot token |
| `Bot__WebhookUrl` | Public webhook URL |
| `Site__BaseUrl` | ztoe.com.ua schedule URL |
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string |
