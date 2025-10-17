using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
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
        
        // Mode édition simple
        private bool _isEditMode = false;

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

        public void ShowItems(IEnumerable<PlantItem> items)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                var itemsList = items?.ToList() ?? new List<PlantItem>();
                
                // Reconstruire la liste complète
                _plantItems.Clear();
                foreach (var item in itemsList)
                {
                    _plantItems.Add(item);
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
        private async void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
        {
            var searchText = e.NewTextValue?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(searchText))
            {
                SuggestionsView.IsVisible = false;
                SuggestionsView.ItemsSource = null;
                return;
            }

            // Rechercher les plantes avec détails
            var suggestions = await _plantLibrary.SearchPlantsWithDetailsAsync(searchText);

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

        // Sélection d'une suggestion via Tap
        private async void OnSuggestionTapped(object? sender, TappedEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine($"[CulturePage] OnSuggestionTapped appelé");
            
            if (e.Parameter is PlantSuggestion selectedPlant)
            {
                System.Diagnostics.Debug.WriteLine($"[CulturePage] Plante sélectionnée: {selectedPlant.Name}");
                
                // Afficher une alerte pour déboguer
                await DisplayAlert("Debug", $"Plante sélectionnée: {selectedPlant.Name}", "OK");
                
                // Masquer les suggestions immédiatement
                SuggestionsView.IsVisible = false;
                
                // Vider le champ
                if (SearchBar != null) SearchBar.Text = string.Empty;
                
                // Ajouter la plante via le contrôleur
                System.Diagnostics.Debug.WriteLine($"[CulturePage] Déclenchement AddRequested pour: {selectedPlant.Name}");
                AddRequested?.Invoke(selectedPlant.Name);
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[CulturePage] Aucune plante sélectionnée");
                await DisplayAlert("Debug", "Aucune plante sélectionnée", "OK");
            }
        }

        // Validation manuelle (Enter)
        private async void OnSearchCompleted(object? sender, EventArgs e)
        {
            var text = SearchBar?.Text?.Trim();
            if (string.IsNullOrWhiteSpace(text)) return;

            // Chercher une correspondance exacte dans la bibliothèque
            var plant = await _plantLibrary.GetPlantByNameAsync(text);

            if (plant != null)
            {
                AddRequested?.Invoke(plant.Name);
                if (SearchBar != null) SearchBar.Text = string.Empty;
                SuggestionsView.IsVisible = false;
            }
            else
            {
                await DisplayAlert("Plante inconnue", 
                    $"'{text}' n'est pas dans la bibliothèque. Utilisez l'autocomplétion.", 
                    "OK");
            }
        }

        // Basculer le mode édition
        private void OnEditModeToggle(object? sender, EventArgs e)
        {
            _isEditMode = !_isEditMode;
            
            System.Diagnostics.Debug.WriteLine($"[CulturePage] Mode édition: {_isEditMode}");
            
            // Mettre à jour l'apparence du FAB
            if (EditButton != null)
            {
                EditButton.BackgroundColor = _isEditMode 
                    ? Color.FromArgb("#F44336") // Rouge
                    : Color.FromArgb("#4CAF50"); // Vert
            }
            
            // Forcer le rechargement visuel des items
            RefreshItemsVisibility();
        }
        
        // Quitter le mode édition en cliquant sur le fond
        private void OnBackgroundTapped(object? sender, EventArgs e)
        {
            if (_isEditMode)
            {
                System.Diagnostics.Debug.WriteLine("[CulturePage] Clic sur le fond - Sortie du mode édition");
                _isEditMode = false;
                
                // Mettre à jour l'apparence du FAB
                if (EditButton != null)
                {
                    EditButton.BackgroundColor = Color.FromArgb("#4CAF50"); // Vert
                }
                
                // Forcer le rechargement visuel des items
                RefreshItemsVisibility();
            }
        }
        
        private void RefreshItemsVisibility()
        {
            // Recharger la collection pour mettre à jour la visibilité
            var items = _plantItems.ToList();
            _plantItems.Clear();
            foreach (var item in items)
            {
                _plantItems.Add(item);
            }
        }
        
        // Appelé quand une carte est chargée
        private void OnItemCardLoaded(object? sender, EventArgs e)
        {
            if (sender is not Border border) return;
            
            // Appliquer l'apparence selon le mode
            if (_isEditMode)
            {
                border.BackgroundColor = Color.FromArgb("#FFEBEE"); // Rouge très clair
                border.Opacity = 0.95;
            }
            else
            {
                border.BackgroundColor = Colors.White;
                border.Opacity = 1.0;
            }
            
            // Gérer la visibilité du chevron
            if (border.Content is Grid grid)
            {
                var chevronIcon = grid.Children
                    .OfType<Label>()
                    .FirstOrDefault(l => Grid.GetRow(l) == 2 && Grid.GetColumn(l) == 1);
                
                if (chevronIcon != null)
                {
                    chevronIcon.IsVisible = !_isEditMode;
                }
            }
        }

        // Tap sur une carte pour ouvrir les infos ou supprimer
        private async void OnItemTapped(object? sender, TappedEventArgs e)
        {
            if (e.Parameter is string plantName)
            {
                if (_isEditMode)
                {
                    // En mode édition, demander confirmation avant de supprimer
                    bool confirm = await DisplayAlert(
                        "Supprimer la plante",
                        $"Êtes-vous sûr de vouloir supprimer « {plantName} » ?",
                        "Supprimer",
                        "Annuler"
                    );
                    
                    if (confirm)
                    {
                        ItemDeleteRequested?.Invoke(plantName);
                    }
                }
                else
                {
                    // En mode normal, ouvrir les infos
                    ItemInfoRequested?.Invoke(plantName);
                }
            }
        }

        private void OnItemDelete(object? sender, EventArgs e)
        {
            string? title = null;
            
            // Gérer les deux types de sender (Button ou TapGestureRecognizer)
            if (sender is Button btn && btn.CommandParameter is string btnTitle)
            {
                title = btnTitle;
            }
            else if (sender is TapGestureRecognizer tgr && tgr.CommandParameter is string tgrTitle)
            {
                title = tgrTitle;
            }
            
            if (!string.IsNullOrEmpty(title))
            {
                ItemDeleteRequested?.Invoke(title);
            }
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
