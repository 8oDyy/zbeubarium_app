using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using zbeubarium_app.Services;
using zbeubarium_app.Views;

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

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            // Enregistrer les services
            builder.Services.AddSingleton<MqttService>();
            
            // Enregistrer les pages
            builder.Services.AddTransient<MqttTestPage>();

            return builder.Build();
        }
    }
}
