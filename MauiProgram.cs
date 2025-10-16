using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using zbeubarium_app.Services;
using zbeubarium_app.Views;
using zbeubarium_app.Helpers;
using zbeubarium_app.Controllers;

namespace zbeubarium_app
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            // --- Configuration (ordre: appsettings.json -> secrets -> env) ---
            builder.Configuration
                   .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                   .AddEnvironmentVariables();

#if DEBUG
            builder.Logging.AddDebug();
            builder.Configuration.AddUserSecrets<App>();
#endif

            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // --- Services applicatifs ---
            builder.Services.AddSingleton<MqttService>();
            builder.Services.AddSingleton<PlantLibraryService>();
            
            // Helper pour construire l'URL de base
            string GetBaseUrl(string host)
            {
                if (host.StartsWith("http://") || host.StartsWith("https://"))
                    return host;
                return $"http://{host}";
            }
            
            var baseUrl = GetBaseUrl(Secret.MqttHost);
            
            // AuthService avec HttpClient configuré
            builder.Services.AddHttpClient<AuthService>(c =>
            {
                c.BaseAddress = new Uri(baseUrl);
                c.Timeout = TimeSpan.FromSeconds(30);
            });

            // Azure API via HttpClientFactory (dépend de AuthService)
            builder.Services.AddHttpClient<AzureApiService>(c =>
            {
                c.BaseAddress = new Uri(baseUrl);
                c.Timeout = TimeSpan.FromSeconds(15);
            });

            // IA GitHub via HttpClientFactory (timeout + base URL)
            builder.Services.AddHttpClient<GitHubAiService>(c =>
            {
                c.BaseAddress = new Uri("https://models.inference.ai.azure.com/");
                c.Timeout = TimeSpan.FromSeconds(60);
            });

            // Perenual API via HttpClientFactory
            builder.Services.AddHttpClient<PerenualApiService>(c =>
            {
                c.BaseAddress = new Uri("https://perenual.com/");
                c.Timeout = TimeSpan.FromSeconds(30);
            });

            // --- Controllers ---
            builder.Services.AddTransient<AuthController>();
            builder.Services.AddTransient<CultureController>();

            // --- Pages ---
            builder.Services.AddSingleton<AccueilPage>();
            builder.Services.AddSingleton<CulturePage>();
            builder.Services.AddTransient<InfoPage>();
            builder.Services.AddTransient<ChatPage>();

            var app = builder.Build();

            // ServiceProvider accessible partout
            ServiceHelper.Init(app.Services);

            return app;
        }
    }
}