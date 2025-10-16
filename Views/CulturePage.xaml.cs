using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using zbeubarium_app.Controllers;
using zbeubarium_app.Services;
using zbeubarium_app.Helpers;
using zbeubarium_app.Models;

namespace zbeubarium_app.Views
{
    public partial class CulturePage : ContentPage
    {
        // Événements pour le contrôleur
        public event Action<string>? AddRequested;
        public event Action<string>? ItemDeleteRequested;
        public event Action<string>? ItemInfoRequested;
        private CultureController? _controller;
        private bool _isAttached;
        
        // Collection des plantes
        private ObservableCollection<PlantItem> _plantItems = new();
        
        // Service de bibliothèque de plantes
        private readonly PlantLibraryService _plantLibrary;
        
        // Cache des noms de plantes pour l'autocomplétion
        private List<string> _allPlantNames = new();

        public CulturePage()
        {
            InitializeComponent();

            // Récupérer le service de bibliothèque
            _plantLibrary = ServiceHelper.GetService<PlantLibraryService>();

            // Préfs d'UI
            Shell.SetNavBarIsVisible(this, true);
            NavigationPage.SetHasNavigationBar(this, true);
            Shell.SetTabBarIsVisible(this, false);
            
            // Charger les plantes de manière asynchrone
            _ = LoadPlantNamesAsync();
        }
        
        private async Task LoadPlantNamesAsync()
        {
            try
            {
                var plants = await _plantLibrary.LoadPlantsAsync();
                _allPlantNames = plants.Select(p => p.Name).ToList();
                System.Diagnostics.Debug.WriteLine($"[CulturePage] {_allPlantNames.Count} noms de plantes chargés");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[CulturePage] Erreur chargement plantes: {ex.Message}");
            }
        }

        // ======================= API depuis le contrôleur (callbacks Vue) =======================

        public void ShowLoading(bool isLoading)
        {
            MainThread.BeginInvokeOnMainThread(() => IsBusy = isLoading);
        }

        public void ShowSelection(string? name)
        {
            // Pas besoin de sélection pour l'instant
        }

        public void ShowItems(IEnumerable<string> items)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                var itemsList = items?.ToList() ?? new List<string>();
                
                // Reconstruire la liste complète
                _plantItems.Clear();
                foreach (var name in itemsList)
                {
                    _plantItems.Add(new PlantItem { Name = name });
                }
                
                if (ListView.ItemsSource == null)
                {
                    ListView.ItemsSource = _plantItems;
                }
            });
        }
        

        // Bandeau info/erreur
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

        // Autocomplétion - Changement de texte
        private void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
        {
            var searchText = e.NewTextValue?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(searchText))
            {
                SuggestionsView.IsVisible = false;
                SuggestionsView.ItemsSource = null;
                return;
            }

            // Filtrer les plantes qui correspondent
            var suggestions = _allPlantNames
                .Where(p => p.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                .Take(10)
                .ToList();

            if (suggestions.Any())
            {
                SuggestionsView.ItemsSource = suggestions;
                SuggestionsView.IsVisible = true;
            }
            else
            {
                SuggestionsView.IsVisible = false;
            }
        }

        // Sélection d'une suggestion
        private void OnSuggestionSelected(object? sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is string selectedPlant)
            {
                // Masquer les suggestions immédiatement
                SuggestionsView.IsVisible = false;
                SuggestionsView.SelectedItem = null;
                
                // Vider le champ
                if (SearchBar != null) SearchBar.Text = string.Empty;
                
                // Ajouter la plante via le contrôleur
                AddRequested?.Invoke(selectedPlant);
            }
        }

        // Validation manuelle (Enter)
        private void OnSearchCompleted(object? sender, EventArgs e)
        {
            var text = SearchBar?.Text?.Trim();
            if (string.IsNullOrWhiteSpace(text)) return;

            // Chercher une correspondance exacte
            var exactMatch = _allPlantNames.FirstOrDefault(p => 
                p.Equals(text, StringComparison.OrdinalIgnoreCase));

            if (exactMatch != null)
            {
                AddRequested?.Invoke(exactMatch);
                if (SearchBar != null) SearchBar.Text = string.Empty;
                SuggestionsView.IsVisible = false;
            }
            else
            {
                DisplayAlert("Plante inconnue", 
                    $"'{text}' n'est pas dans la liste. Utilisez l'autocomplétion.", 
                    "OK");
            }
        }

        // Tap sur une carte pour ouvrir les infos
        private void OnItemTapped(object? sender, TappedEventArgs e)
        {
            if (e.Parameter is string plantName)
            {
                ItemInfoRequested?.Invoke(plantName);
            }
        }

        private void OnItemDelete(object? sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is string title)
                ItemDeleteRequested?.Invoke(title);
        }


        // Barre de navigation basse (routes Shell)
        private async void OnNavTapped(object? sender, TappedEventArgs e)
        {
            var route = e?.Parameter?.ToString();
            if (string.IsNullOrWhiteSpace(route)) return;
            await Shell.Current.GoToAsync($"//{route}");
        }

        private async void OnOpenChatModal(object? sender, EventArgs e)
        {
            var aiService = ServiceHelper.GetService<GitHubAiService>();
            var navPage = new NavigationPage(new ChatPage(aiService))
            {
                BarBackgroundColor = Colors.Transparent,
                BarTextColor = Colors.Transparent
            };
            NavigationPage.SetHasNavigationBar(navPage, false);
            await Navigation.PushModalAsync(navPage);
        }

        private async void OnOpenProfileModal(object? sender, EventArgs e)
        {
            var navPage = new NavigationPage(new ProfilePage())
            {
                BarBackgroundColor = Colors.Transparent,
                BarTextColor = Colors.Transparent
            };
            NavigationPage.SetHasNavigationBar(navPage, false);
            await Navigation.PushModalAsync(navPage);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            Shell.SetNavBarIsVisible(this, false);
            NavigationPage.SetHasNavigationBar(this, false);
            Shell.SetTabBarIsVisible(this, false);

            _controller ??= ServiceHelper.GetService<CultureController>();

            if (!_isAttached)
            {
                _controller.Attach(this);
                _isAttached = true;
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
