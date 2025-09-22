using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace zbeubarium_app
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            // NE PAS toucher à MainPage ici
        }

        // C’est ici qu’on fixe la page racine
        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell()); // ton Shell avec les onglets
        }
    }
}