using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using zbeubarium_app.Services;   // ✅ ton service MQTT
using zbeubarium_app.Views;      // ✅ tes pages

namespace zbeubarium_app
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // ✅ Enregistrer ton service MQTT en singleton (1 instance partagée)
            builder.Services.AddSingleton<MqttService>();

            // ✅ Enregistrer tes pages
            builder.Services.AddSingleton<AccueilPage>();
            builder.Services.AddSingleton<ActionsPage>();
            builder.Services.AddSingleton<CulturePage>();
            builder.Services.AddSingleton<InfoPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}