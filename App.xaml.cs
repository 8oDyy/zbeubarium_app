using zbeubarium_app.Controllers;
using zbeubarium_app.Services;
using zbeubarium_app.Views;
using zbeubarium_app.Helpers;

namespace zbeubarium_app;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    // Démarrer sur LoginPage ou AppShell selon l'état de connexion
    protected override Window CreateWindow(IActivationState? activationState)
    {
        // Vérifier si l'utilisateur est déjà connecté
        var isLoggedIn = Preferences.Get("is_logged_in", false);
        var userId = Preferences.Get("user_id", "0");
        
        if (isLoggedIn && userId != "0")
        {
            // Utilisateur déjà connecté, aller directement à l'app
            System.Diagnostics.Debug.WriteLine($"[App] Utilisateur déjà connecté (ID: {userId})");
            MainPage = new AppShell();
        }
        else
        {
            // Pas de session, aller à la page de login
            System.Diagnostics.Debug.WriteLine("[App] Pas de session, affichage du login");
            var authController = ServiceHelper.GetService<AuthController>();
            MainPage = new NavigationPage(new LoginPage(authController))
            {
                BarBackgroundColor = Colors.Transparent,
                BarTextColor = Colors.Transparent
            };
            NavigationPage.SetHasNavigationBar(MainPage as NavigationPage, false);
        }

        return new Window(MainPage);
    }
}
