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
        
        // Aller directement à la page de login (désactivation de la vérification de session)
        MainPage = new NavigationPage(new LoginPage(authController))
        {
            BarBackgroundColor = Color.FromArgb("#1A1A1A"),
            BarTextColor = Colors.White
        };

        return new Window(MainPage);
    }
}
