using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using zbeubarium_app.Controllers;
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

            // Enregistrement des services
            builder.Services.AddSingleton<AuthService>();
            
            // Enregistrement des controllers
            builder.Services.AddSingleton<AuthController>();
            builder.Services.AddSingleton<CultureController>();
            
            // Enregistrement des pages
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<RegisterPage>();
            builder.Services.AddTransient<CulturePage>();

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
