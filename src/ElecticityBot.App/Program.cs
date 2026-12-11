using ElecticityBot.App.Common.Interfaces;
using ElecticityBot.App.Common.Settings;
using ElecticityBot.App.Data;
using ElecticityBot.App.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Polly;
using Serilog;
using Telegram.Bot;

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(new ConfigurationBuilder()
        .AddJsonFile("appsettings.json")
        .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")}.json", optional: true)
        .Build())
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    builder.Services.AddOptions<BotSettings>()
        .BindConfiguration(BotSettings.SectionName)
        .ValidateOnStart();

    builder.Services.AddOptions<SiteSettings>()
        .BindConfiguration(SiteSettings.SectionName)
        .ValidateOnStart();

    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(connectionString));

    builder.Services.AddSingleton<ITelegramBotClient>(sp => {
        var settings = sp.GetRequiredService<IOptions<BotSettings>>().Value;
        return new TelegramBotClient(settings.Token);
    });

    builder.Services.AddHttpClient("SiteParser")
        .AddStandardResilienceHandler(options => {
            options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(15);
            options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(60);
            options.Retry.MaxRetryAttempts = 3;
            options.Retry.Delay = TimeSpan.FromSeconds(2);
            options.Retry.BackoffType = DelayBackoffType.Exponential;
        });

    builder.Services.AddScoped<IUserRepository, UserRepository>();
    builder.Services.AddScoped<IScheduleRepository, ScheduleRepository>();

    builder.Services.AddControllers();

    var app = builder.Build();

    app.UseHttpsRedirection();
    app.MapControllers();

    var botSettings = app.Services.GetRequiredService<IOptions<BotSettings>>().Value;

    if (string.IsNullOrEmpty(botSettings.WebhookUrl))
    {
        Log.Information("Running in polling mode (local development)");
    }
    else
    {
        await app.Services.GetRequiredService<ITelegramBotClient>()
            .SetWebhook(botSettings.WebhookUrl);

        Log.Information("Webhook set to {Url}", botSettings.WebhookUrl);
    }

    Log.Information("Bot started");
    await app.RunAsync();
}
catch (Exception e)
{
    Log.Fatal(e, "Application failed to start");
}
finally
{
    Log.CloseAndFlush();
}