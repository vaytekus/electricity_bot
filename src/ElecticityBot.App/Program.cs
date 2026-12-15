using ElecticityBot.App.Common.Behaviors;
using ElecticityBot.App.Common.Interfaces;
using ElecticityBot.App.Common.Settings;
using ElecticityBot.App.Data;
using ElecticityBot.App.Features.Command.RegisterUser;
using ElecticityBot.App.Features.Command.SelectQueue;
using ElecticityBot.App.Features.Command.Unsubscribe;
using ElecticityBot.App.Features.Query.GetTodaySchedule;
using ElecticityBot.App.Services;
using ElecticityBot.App.Telegram;
using FluentValidation;
using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Polly;
using Serilog;
using Telegram.Bot;

System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureAppConfiguration(config =>
    {
        config.AddJsonFile("appsettings.json", optional: true);
        config.AddEnvironmentVariables();
    })
    .UseSerilog((context, _, config) =>
        config.ReadFrom.Configuration(context.Configuration))
    .ConfigureServices((context, services) =>
    {
        services.AddOptions<BotSettings>()
            .BindConfiguration(BotSettings.SectionName)
            .ValidateOnStart();

        services.AddOptions<SiteSettings>()
            .BindConfiguration(SiteSettings.SectionName)
            .ValidateOnStart();

        var connectionString = context.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddSingleton<ITelegramBotClient>(sp =>
        {
            var settings = sp.GetRequiredService<IOptions<BotSettings>>().Value;
            return new TelegramBotClient(settings.Token);
        });

        services.AddHttpClient("SiteParser")
            .AddStandardResilienceHandler(options =>
            {
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(15);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(60);
                options.Retry.MaxRetryAttempts = 3;
                options.Retry.Delay = TimeSpan.FromSeconds(2);
                options.Retry.BackoffType = DelayBackoffType.Exponential;
            });

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IScheduleRepository, ScheduleRepository>();

        services.AddSingleton<IScheduleParserService, ScheduleParserService>();
        services.AddScoped<ScheduleSyncJob>();

        services.AddScoped<IValidator<SelectQueueCommand>, SelectQueueCommandValidator>();

        services.AddScoped<IQueryHandler<GetTodayScheduleQuery, GetTodayScheduleResult>, GetTodayScheduleQueryHandler>();

        services.AddScoped<ICommandHandler<RegisterUserCommand>, RegisterUserCommandHandler>();
        services.AddScoped<ICommandHandler<SelectQueueCommand>, SelectQueueCommandHandler>();
        services.AddScoped<ICommandHandler<UnsubscribeCommand>, UnsubscribeCommandHandler>();

        services.Decorate<ICommandHandler<RegisterUserCommand>, ValidationCommandHandlerDecorator<RegisterUserCommand>>();
        services.Decorate<ICommandHandler<SelectQueueCommand>, ValidationCommandHandlerDecorator<SelectQueueCommand>>();
        services.Decorate<ICommandHandler<UnsubscribeCommand>, ValidationCommandHandlerDecorator<UnsubscribeCommand>>();

        services.AddScoped<BotHandler>();
    })
    .Build();

await host.RunAsync();
