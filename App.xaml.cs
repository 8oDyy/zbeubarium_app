using zbeubarium_app.Controllers;
using zbeubarium_app.Services;
using zbeubarium_app.Views;

namespace zbeubarium_app;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    // Démarrer sur LoginPage au lieu de AppShell
    protected override Window CreateWindow(IActivationState? activationState)
    {
        // Créer les dépendances manuellement
        var authService = new AuthService();
        var authController = new AuthController(authService);
        
        // Vérifier si une session existe déjà
        Task.Run(async () =>
        {
            var hasSession = await authController.CheckExistingSessionAsync();
            
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (hasSession)
                {
                    // Session valide, aller directement à l'app
                    MainPage = new AppShell();
                }
                else
                {
                    // Pas de session, afficher le login avec NavigationPage pour permettre la navigation
                    MainPage = new NavigationPage(new LoginPage(authController))
                    {
                        BarBackgroundColor = Color.FromArgb("#1A1A1A"),
                        BarTextColor = Colors.White
                    };
                }
            });
        });

        // Page temporaire pendant la vérification
        MainPage = new ContentPage 
        { 
            Content = new ActivityIndicator 
            { 
                IsRunning = true, 
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Center,
                Color = Colors.Green
            },
            BackgroundColor = Color.FromArgb("#1A1A1A")
        };

        return new Window(MainPage);
    }
}
