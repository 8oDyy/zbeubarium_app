using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using zbeubarium_app.Models; // <-- ton namespace Models

namespace zbeubarium_app.Views
{
    public partial class AccueilPage : ContentPage
    {
        public AccueilPage()
        {
            InitializeComponent();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            // barre de nav
            SetSelected("accueil");

            // favoris
            AppState.FavoriteChanged += OnFavoriteChanged;
            UpdateFavoriteLabel(AppState.FavoriteCulture);
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            AppState.FavoriteChanged -= OnFavoriteChanged;
        }

        // ---------- barre de nav : UNE SEULE méthode ----------
        private async void OnNavTapped(object sender, TappedEventArgs e)
        {
            var route = e?.Parameter as string;          // récupère "actions" | "accueil" | "culture"
            if (string.IsNullOrWhiteSpace(route)) return;

            SetSelected(route);
            await Shell.Current.GoToAsync($"//{route}");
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
            FavoriteCultureLabel.Text = $"Ta culture favorite dans le terrarium est {display} !";
        }
    }
}
