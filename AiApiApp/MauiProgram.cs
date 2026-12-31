using Microsoft.Extensions.Logging;
using AiApiApp.Data;
using AiApiApp.Services;
using AiApiApp.ViewModels;
using AiApiApp.Views;

namespace AiApiApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            // ── Data Layer ────────────────────────────────────────────────────
            // AppDatabase needs the on-device path; resolved at runtime via FileSystem
            builder.Services.AddSingleton<AppDatabase>(_ =>
                new AppDatabase(
                    Path.Combine(FileSystem.AppDataDirectory, "aiapi.db3")));

            builder.Services.AddSingleton<IRequestRepository,  RequestRepository>();
            builder.Services.AddSingleton<IResultRepository,   ResultRepository>();
            builder.Services.AddSingleton<IWorkflowRepository, WorkflowRepository>();
            builder.Services.AddSingleton<ILogRepository,      LogRepository>();
            builder.Services.AddSingleton<IDatabaseService,    DatabaseService>();

            // ── HTTP / Scraping ───────────────────────────────────────────────
            builder.Services.AddHttpClient("scraper");
            builder.Services.AddSingleton<IWebScrapingService, WebScrapingService>();
            builder.Services.AddSingleton<IHtmlViewBuilderService, HtmlViewBuilderService>();

            // ── AI / Extraction ───────────────────────────────────────────────
            builder.Services.AddSingleton<GeminiService>();
            builder.Services.AddSingleton<IGeminiIntegrationService, GeminiIntegrationService>();
            builder.Services.AddSingleton<IExtractionService, ExtractionService>();
            builder.Services.AddSingleton<ISchedulingService, SchedulingService>();

            // ── ViewModels ────────────────────────────────────────────────────
            builder.Services.AddTransient<FeedViewModel>();
            builder.Services.AddTransient<RequestsViewModel>();
            builder.Services.AddTransient<AddRequestViewModel>();
            builder.Services.AddTransient<RequestDetailsViewModel>();
            builder.Services.AddTransient<ResultDetailsViewModel>();
            builder.Services.AddTransient<SettingsViewModel>();

            // ── Views ─────────────────────────────────────────────────────────
            builder.Services.AddTransient<HomePage>();
            builder.Services.AddTransient<FeedPage>();
            builder.Services.AddTransient<RequestsListPage>();
            builder.Services.AddTransient<AddSourcePage>();
            builder.Services.AddTransient<RequestDetailsPage>();
            builder.Services.AddTransient<ResultDetailsPage>();
            builder.Services.AddTransient<SettingsPage>();

            return builder.Build();
        }
    }
}

