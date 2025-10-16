using Microsoft.Maui.ApplicationModel; // MainThread
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using zbeubarium_app.Controllers;
using zbeubarium_app.Models;
using zbeubarium_app.Services;

namespace zbeubarium_app.Views
{
    public partial class CulturePage : ContentPage
    {
        // === Événements consommés par le contrôleur (hérités de ta version) ===
        public event Action<string>? AddRequested;
        public event Action? RemoveRequested;
        public event Action? FavoriteRequested; // étoile globale (si tu l’utilises encore)

        // Événements par item
        public event Action<string>? ItemFavoriteRequested;
        public event Action<string>? ItemDeleteRequested;
        public event Action<string>? ItemInfoRequested;

        // Recherche + pagination API (Perenual/ton backend)
        public event Action<string?>? SearchRequested;
        public event Action? PrevPageRequested;
        public event Action? NextPageRequested;

        private CultureController? _controller;
        private bool _isAttached;

        // Sélection courante (affichée dans SelectedLabel)
        private string? _currentSelection;

        // Petite sélection locale prise en charge par Perenual (0 token)
        private static readonly string[] SUGGESTIONS = { "Radish", "Tomato", "Cucumber", "Lettuce", "Strawberry" };

        public CulturePage()
        {
            InitializeComponent();

            // Préfs d’UI
            Shell.SetNavBarIsVisible(this, true);
            NavigationPage.SetHasNavigationBar(this, true);
            Shell.SetTabBarIsVisible(this, false);
        }

        // ======================= API depuis le contrôleur (callbacks Vue) =======================

        public void ShowLoading(bool isLoading)
        {
            MainThread.BeginInvokeOnMainThread(() => IsBusy = isLoading);
        }

        public void ShowSelection(string? name)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                _currentSelection = name;
                if (SelectedLabel != null)
                    SelectedLabel.Text = string.IsNullOrWhiteSpace(name) ? "Aucune sélection" : name!;
            });
        }

        public void ShowInfo(string? text)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (DetailsLabel != null)
                    DetailsLabel.Text = string.IsNullOrWhiteSpace(text)
                        ? "Sélectionne un élément puis clique sur « ℹ️ »."
                        : text!;
            });
        }

        public void ShowItems(IEnumerable<string> items)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                // Forcer le refresh proprement
                ListView.ItemsSource = null;
                ListView.ItemsSource = items?.ToList() ?? new List<string>();
            });
        }

        public void SetPageLabel(string text)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (PageLabel != null) PageLabel.Text = text ?? string.Empty;
            });
        }

        // Bandeau info/erreur (lié au XAML: Border x:Name="Banner" + Label x:Name="BannerText")
        public void ShowBanner(bool isError, string message)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (Banner is null || BannerText is null) return;

                // Couleurs en cohérence avec le thème “neo-natural”
                Banner.BackgroundColor = isError ? Color.FromArgb("#FFEDEB") : Color.FromArgb("#E8F5E9");
                BannerText.TextColor = isError ? Color.FromArgb("#D26464") : Color.FromArgb("#2F6B3A");
                BannerText.Text = string.IsNullOrWhiteSpace(message) ? string.Empty : message;
                Banner.IsVisible = true;
            });
        }

        private void OnBannerClose(object? sender, EventArgs e)
        {
            if (Banner is not null) Banner.IsVisible = false;
        }

        // ======================= Handlers UI =======================

        // Bouton + (sélection locale, pas de saisie libre)
        private async void OnAddClicked(object? sender, EventArgs e)
        {
            // petite animation
            if (AddButton != null)
            {
                await AddButton.ScaleTo(0.86, 90, Easing.CubicOut);
                await AddButton.ScaleTo(1.0, 140, Easing.BounceOut);
            }

            var pick = await DisplayActionSheet("Choisir une culture", "Annuler", null, SUGGESTIONS);
            if (string.IsNullOrWhiteSpace(pick) || pick == "Annuler") return;

            _currentSelection = pick;
            AddRequested?.Invoke(pick); // le contrôleur mettra à jour la liste/sélection
            ShowSelection(pick);
        }

        // Recherche & pagination
        private void OnSearchClicked(object? sender, EventArgs e)
            => SearchRequested?.Invoke(SearchBar?.Text);

        private void OnPrevClicked(object? sender, EventArgs e)
            => PrevPageRequested?.Invoke();

        private void OnNextClicked(object? sender, EventArgs e)
            => NextPageRequested?.Invoke();

        // Actions par item (depuis les boutons de la ligne)
        private void OnItemFavorite(object? sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is string title)
                ItemFavoriteRequested?.Invoke(title);
        }

        private void OnItemDelete(object? sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is string title)
                ItemDeleteRequested?.Invoke(title);
        }

        private void OnItemInfo(object? sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is string title)
                ItemInfoRequested?.Invoke(title); // Le contrôleur fera l’appel API et renverra ShowInfo(...)
        }

        // Test API (toolbar)
        private async void OnTestApi(object? sender, EventArgs e)
        {
            if (_controller is null)
            {
                await DisplayAlert("Test API", "Contrôleur non initialisé.", "OK");
                return;
            }

            try
            {
                ShowLoading(true);
                await _controller.SmokeTestAsync();
                ShowBanner(false, "API opérationnelle.");
            }
            catch (Exception ex)
            {
                ShowBanner(true, $"Échec API : {ex.Message}");
            }
            finally
            {
                ShowLoading(false);
            }
        }

        // Barre de navigation basse (routes Shell)
        private async void OnNavTapped(object? sender, TappedEventArgs e)
        {
            var route = e?.Parameter?.ToString();
            if (string.IsNullOrWhiteSpace(route)) return;
            if (route.Equals("culture", StringComparison.OrdinalIgnoreCase)) return; // déjà sur place
            await Shell.Current.GoToAsync($"///{route}");
        }

        // ======================= Cycle de vie Vue =======================

        protected override void OnAppearing()
        {
            base.OnAppearing();

            Shell.SetNavBarIsVisible(this, true);
            NavigationPage.SetHasNavigationBar(this, true);
            Shell.SetTabBarIsVisible(this, false);

            _controller ??= new CultureController();

            if (!_isAttached)
            {
                _controller.Attach(this);
                _isAttached = true;

                // Seed initial (tu peux l’enlever si le contrôleur pousse sa propre liste au démarrage)
                ShowItems(SUGGESTIONS);
                ShowSelection(null);
                ShowInfo("Clique sur « ℹ️ » après avoir choisi une culture.");
                SetPageLabel(string.Empty);
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();

            if (_controller != null && _isAttached)
            {
                _controller.Detach(this);
                _isAttached = false;
            }
        }
    }
}
