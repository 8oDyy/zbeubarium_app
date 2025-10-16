using Microsoft.Maui.Controls;
using System;
using System.Threading.Tasks;
using zbeubarium_app.Models;
using zbeubarium_app.Services;

namespace zbeubarium_app.Views
{
    public partial class AccueilPage : ContentPage
    {
        public AccueilPage()
        {
            InitializeComponent();
            Shell.SetTabBarIsVisible(this, false);
            Shell.SetNavBarIsVisible(this, true);
            NavigationPage.SetHasNavigationBar(this, true);

        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            SetSelected("accueil");

            // --- Récupération du favori depuis Azure ---
            try
            {
                var azure = new AzureApiService();
                var userId = int.Parse(Preferences.Get("user_id", "0"));
                if (userId > 0)
                {
                    var favs = await azure.GetFavoritesAsync(userId);
                    if (favs.Count > 0)
                    {
                        var fav = favs.Last(); // dernier favori ajouté
                        AppState.FavoriteCulture = fav.Nom_Plante;
                        UpdateFavoriteLabel(fav.Nom_Plante);
                    }
                }
            }
            catch
            {
                // On garde le favori local si l’API ne répond pas
            }

            AppState.FavoriteChanged += OnFavoriteChanged;
            UpdateFavoriteLabel(AppState.FavoriteCulture);
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            AppState.FavoriteChanged -= OnFavoriteChanged;
        }

        // ---------- barre de nav : UNE SEULE méthode ----------
        async void OnNavTapped(object? sender, TappedEventArgs e)
        {
            var route = e?.Parameter?.ToString();
            if (string.IsNullOrWhiteSpace(route)) return;
            if (route.Equals("accueil", StringComparison.OrdinalIgnoreCase)) return; // déjà ici

            // Si la page est déclarée comme ShellContent (dans AppShell.xaml), il faut utiliser une route ABSOLUE :
            await Shell.Current.GoToAsync($"///{route}");
        }


        private void SetSelected(string route)
        {
            // Ces noms doivent exister dans le XAML
            TabActions.BackgroundColor = Colors.Transparent;
            TabAccueil.BackgroundColor = Colors.Transparent;
            TabCulture.BackgroundColor = Colors.Transparent;

            var selected = Color.FromArgb("#D9D3BC");
            switch (route)
            {
                case "actions": TabActions.BackgroundColor = selected; break;
                case "culture": TabCulture.BackgroundColor = selected; break;
                default: TabAccueil.BackgroundColor = selected; break;
            }
        }


        // ---------- favoris ----------
        private void OnFavoriteChanged(string? name) => UpdateFavoriteLabel(name);

        private void UpdateFavoriteLabel(string? name)
        {
            var display = string.IsNullOrWhiteSpace(name) ? "le radis" : name;
            FavoriteCultureLabel.Text = $"Ta culture favorite dans le terrarium est : {display} !";
        }
    }
}
