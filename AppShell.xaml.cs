namespace zbeubarium_app
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            _ = GoToAsync("//accueil"); // page d'accueil au démarrage
        }
    }
}
