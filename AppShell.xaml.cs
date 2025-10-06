using zbeubarium_app.Views;

namespace zbeubarium_app
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Route vers la page Info (hors barre principale)
            Routing.RegisterRoute("info", typeof(InfoPage));

            // Page d'accueil au démarrage
            _ = GoToAsync("//accueil");
        }
    }
}