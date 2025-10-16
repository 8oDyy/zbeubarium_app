using Microsoft.Maui.ApplicationModel; // MainThread
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using zbeubarium_app.Controllers;
using zbeubarium_app.Models;
using zbeubarium_app.Services;
using zbeubarium_app.Helpers;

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
        public event Action<List<string>>? ItemReordered;

        // Recherche + pagination API (Perenual/ton backend)
        public event Action<string?>? SearchRequested;
        public event Action? PrevPageRequested;
        public event Action? NextPageRequested;

        private CultureController? _controller;
        private bool _isAttached;

        // Sélection courante
        private string? _currentSelection;
        
        // Mode édition
        private bool _isEditMode = false;
        
        // Collection observable pour le drag & drop
        private ObservableCollection<PlantItem> _plantItems = new();

        // Liste complète des plantes disponibles
        private static readonly string[] ALL_PLANTS = {
            "Tomato", "Cherry Tomato", "Roma Tomato", "Bell Pepper", "Chili Pepper", "Jalapeño", "Habanero", 
            "Cayenne Pepper", "Eggplant", "Zucchini", "Cucumber", "Pumpkin", "Butternut Squash", "Acorn Squash", 
            "Spaghetti Squash", "Lettuce", "Romaine Lettuce", "Iceberg Lettuce", "Spinach", "Kale", "Swiss Chard", 
            "Arugula", "Cabbage", "Red Cabbage", "Savoy Cabbage", "Broccoli", "Cauliflower", "Brussels Sprouts", 
            "Collard Greens", "Bok Choy", "Napa Cabbage", "Carrot", "Beet", "Radish", "Daikon", "Turnip", "Parsnip", 
            "Potato", "Sweet Potato", "Yam", "Onion", "Red Onion", "White Onion", "Yellow Onion", "Green Onion", 
            "Leek", "Shallot", "Garlic", "Ginger", "Turmeric", "Celery", "Fennel", "Asparagus", "Artichoke", "Pea", 
            "Snow Pea", "Sugar Snap Pea", "Green Bean", "Yellow Wax Bean", "Lima Bean", "Edamame", "Corn", "Okra", 
            "Rhubarb", "Apple", "Pear", "Quince", "Peach", "Nectarine", "Plum", "Apricot", "Cherry", "Sour Cherry", 
            "Strawberry", "Raspberry", "Blackberry", "Blueberry", "Cranberry", "Gooseberry", "Red Currant", 
            "Blackcurrant", "Grape", "Wine Grape", "Kiwi", "Passion Fruit", "Pomegranate", "Fig", "Persimmon", 
            "Mulberry", "Olive", "Orange", "Mandarin", "Clementine", "Tangerine", "Lemon", "Lime", "Grapefruit", 
            "Pomelo", "Banana", "Plantain", "Mango", "Papaya", "Pineapple", "Guava", "Lychee", "Longan", "Starfruit", 
            "Dragon Fruit", "Avocado", "Coconut", "Date Palm", "Basil", "Genovese Basil", "Thai Basil", "Holy Basil", 
            "Spearmint", "Peppermint", "Lemon Balm", "Oregano", "Marjoram", "Thyme", "Lemon Thyme", "Rosemary", 
            "Sage", "Tarragon", "Chives", "Cilantro", "Coriander", "Parsley", "Curly Parsley", "Dill", "Fennel Herb", 
            "Bay Laurel", "Lovage", "Summer Savory", "Winter Savory", "Sorrel", "Stevia", "German Chamomile", 
            "Roman Chamomile", "Calendula", "Nasturtium", "Catnip", "Lemon Verbena", "Sunflower", "Lavender", 
            "Echinacea", "Yarrow", "Zinnia", "French Marigold", "African Marigold", "Petunia", "Begonia", "Dahlia", 
            "Geranium", "Impatiens", "Pansy", "Viola", "Iris", "Tulip", "Daffodil", "Hyacinth", "Crocus", "Peony", 
            "Rose", "Hydrangea", "Azalea", "Rhododendron", "Camellia", "Gardenia", "Tropical Hibiscus", "Hardy Hibiscus", 
            "Bougainvillea", "Wisteria", "Clematis", "Jasmine", "Magnolia", "Japanese Maple", "English Oak", 
            "Silver Birch", "Weeping Willow", "Boxwood", "Juniper", "Leyland Cypress", "Scots Pine", "Blue Spruce", 
            "Atlas Cedar", "Aloe Vera", "Snake Plant", "Spider Plant", "Golden Pothos", "Monstera Deliciosa", 
            "Heartleaf Philodendron", "Fiddle-Leaf Fig", "Peace Lily", "ZZ Plant", "Rubber Plant", "Dracaena Marginata", 
            "Areca Palm", "Parlor Palm", "Ponytail Palm", "Boston Fern", "Maidenhair Fern", "Asparagus Fern", "Agave", 
            "Yucca", "Hosta", "Heuchera", "Coleus", "Caladium", "Canna", "Croton", "Anthurium", "Hellebore", "Foxglove", 
            "Lupine", "Delphinium", "Coneflower", "Black-Eyed Susan", "Coreopsis", "Gaillardia", "Shasta Daisy", "Phlox", 
            "Salvia", "Verbena", "Gaura", "Sedum", "Stonecrop", "Sempervivum", "Euphorbia", "Artemisia", "Russian Sage", 
            "Bamboo", "Banana Musa Basjoo", "Coriander Leaf", "Spring Onion", "Mizuna", "Mustard Greens", "Watercress", 
            "Endive", "Radicchio", "Chicory", "Kohlrabi", "Jerusalem Artichoke", "Salsify", "Scorzonera", "Tatsoi", 
            "Pak Choi", "Mache", "Purslane", "Okra Clemson Spineless", "Chayote", "Tamarillo", "Jujube", "Sea Buckthorn", 
            "Medlar", "Loquat", "Ugli Fruit", "Buddha's Hand", "Kaffir Lime", "Finger Lime", "Feijoa", "Salak", 
            "Breadfruit", "Soursop", "Sapodilla", "Star Apple", "Jackfruit", "Rambutan", "Mangosteen", "Moringa", 
            "Amaranth Greens", "Malabar Spinach", "New Zealand Spinach", "Nopal Cactus", "Prickly Pear", "Watermelon", 
            "Cantaloupe", "Honeydew", "Casaba Melon", "Galia Melon", "Canary Melon", "Bitter Melon", "Bottle Gourd", 
            "Luffa", "Ash Gourd", "Tinda", "Snake Gourd", "Winged Bean", "Hyacinth Bean", "Yardlong Bean", "Pigeon Pea", 
            "Black Gram", "Mung Bean"
        };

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
            });
        }

        public void ShowItems(IEnumerable<string> items)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                var itemsList = items?.ToList() ?? new List<string>();
                
                // Si la collection est vide, on l'initialise
                if (_plantItems.Count == 0 && itemsList.Count > 0)
                {
                    for (int i = 0; i < itemsList.Count; i++)
                    {
                        _plantItems.Add(new PlantItem
                        {
                            Name = itemsList[i],
                            IsEditMode = _isEditMode,
                            IsFavorite = i == 0
                        });
                    }
                    
                    if (ListView.ItemsSource == null)
                    {
                        ListView.ItemsSource = _plantItems;
                    }
                }
                else
                {
                    // Mise à jour intelligente : ajouter/supprimer uniquement ce qui a changé
                    var currentNames = _plantItems.Select(p => p.Name).ToList();
                    var newNames = itemsList;
                    
                    // Supprimer les items qui n'existent plus
                    for (int i = _plantItems.Count - 1; i >= 0; i--)
                    {
                        if (!newNames.Contains(_plantItems[i].Name))
                        {
                            _plantItems.RemoveAt(i);
                        }
                    }
                    
                    // Ajouter les nouveaux items
                    foreach (var name in newNames)
                    {
                        if (!currentNames.Contains(name))
                        {
                            _plantItems.Add(new PlantItem
                            {
                                Name = name,
                                IsEditMode = _isEditMode,
                                IsFavorite = false
                            });
                        }
                    }
                    
                    // Réorganiser si nécessaire
                    for (int i = 0; i < newNames.Count && i < _plantItems.Count; i++)
                    {
                        var targetIndex = _plantItems.ToList().FindIndex(p => p.Name == newNames[i]);
                        if (targetIndex != -1 && targetIndex != i)
                        {
                            var item = _plantItems[targetIndex];
                            _plantItems.RemoveAt(targetIndex);
                            _plantItems.Insert(i, item);
                        }
                    }
                    
                    // Mettre à jour le favori
                    for (int i = 0; i < _plantItems.Count; i++)
                    {
                        _plantItems[i].IsFavorite = i == 0;
                    }
                }
                
                UpdateEditModeUI();
            });
        }
        
        /// <summary>
        /// Met à jour l'UI selon le mode édition
        /// </summary>
        private void UpdateEditModeUI()
        {
            // Mettre à jour le bouton Modifier/Terminer
            if (EditButton != null)
            {
                EditButton.Text = _isEditMode ? "Terminer" : "Modifier";
                EditButton.BackgroundColor = _isEditMode 
                    ? Color.FromArgb("#F44336") 
                    : Color.FromArgb("#4CAF50");
            }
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

        // Basculer le mode édition
        private void OnEditModeToggle(object? sender, EventArgs e)
        {
            _isEditMode = !_isEditMode;
            
            // Mettre à jour tous les items
            foreach (var item in _plantItems)
            {
                item.IsEditMode = _isEditMode;
            }
            
            UpdateEditModeUI();
            
            ShowBanner(false, _isEditMode 
                ? "Mode édition activé. Utilisez ↑↓ pour réorganiser (la 1ère = favori affiché en accueil)" 
                : "Mode édition désactivé");
        }

        // Boutons de réorganisation ↑↓
        private void OnMoveUp(object? sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is string plantName)
            {
                var item = _plantItems.FirstOrDefault(p => p.Name == plantName);
                if (item == null) return;

                var index = _plantItems.IndexOf(item);
                if (index > 0)
                {
                    // Échanger avec l'élément au-dessus
                    _plantItems.RemoveAt(index);
                    _plantItems.Insert(index - 1, item);
                    
                    // Mettre à jour les favoris
                    for (int i = 0; i < _plantItems.Count; i++)
                    {
                        _plantItems[i].IsFavorite = i == 0;
                    }
                    
                    // Notifier le contrôleur
                    var orderedNames = _plantItems.Select(p => p.Name).ToList();
                    ItemReordered?.Invoke(orderedNames);
                    
                    ShowBanner(false, $"« {plantName} » monté. {_plantItems[0].Name} est le favori.");
                }
            }
        }

        private void OnMoveDown(object? sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is string plantName)
            {
                var item = _plantItems.FirstOrDefault(p => p.Name == plantName);
                if (item == null) return;

                var index = _plantItems.IndexOf(item);
                if (index < _plantItems.Count - 1)
                {
                    // Échanger avec l'élément en-dessous
                    _plantItems.RemoveAt(index);
                    _plantItems.Insert(index + 1, item);
                    
                    // Mettre à jour les favoris
                    for (int i = 0; i < _plantItems.Count; i++)
                    {
                        _plantItems[i].IsFavorite = i == 0;
                    }
                    
                    // Notifier le contrôleur
                    var orderedNames = _plantItems.Select(p => p.Name).ToList();
                    ItemReordered?.Invoke(orderedNames);
                    
                    ShowBanner(false, $"« {plantName} » descendu. {_plantItems[0].Name} est le favori.");
                }
            }
        }

        // Drag & Drop handlers
        private void OnDragStarting(object? sender, DragStartingEventArgs e)
        {
            // Autoriser le drag uniquement en mode édition
            if (!_isEditMode)
            {
                e.Cancel = true;
                return;
            }

            if (sender is Border border && border.BindingContext is PlantItem item)
            {
                e.Data.Properties["Item"] = item;
                System.Diagnostics.Debug.WriteLine($"[Drag] Start: {item.Name}");
            }
        }

        private void OnDragOver(object? sender, DragEventArgs e)
        {
            // Accepter le drop uniquement en mode édition
            if (_isEditMode)
            {
                e.AcceptedOperation = DataPackageOperation.Copy;
            }
            else
            {
                e.AcceptedOperation = DataPackageOperation.None;
            }
        }

        private void OnDrop(object? sender, DropEventArgs e)
        {
            if (!_isEditMode) return;

            if (e.Data.Properties.TryGetValue("Item", out var draggedObj) && draggedObj is PlantItem draggedItem)
            {
                if (sender is Border border && border.BindingContext is PlantItem targetItem)
                {
                    System.Diagnostics.Debug.WriteLine($"[Drop] {draggedItem.Name} → {targetItem.Name}");
                    
                    var draggedIndex = _plantItems.IndexOf(draggedItem);
                    var targetIndex = _plantItems.IndexOf(targetItem);

                    if (draggedIndex != -1 && targetIndex != -1 && draggedIndex != targetIndex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[Drop] Swap index {draggedIndex} ↔ {targetIndex}");
                        
                        // Méthode 1: Retirer et réinsérer pour forcer la mise à jour visuelle
                        var draggedItem_copy = _plantItems[draggedIndex];
                        var targetItem_copy = _plantItems[targetIndex];
                        
                        // Retirer les deux items (en commençant par le plus grand index)
                        if (draggedIndex > targetIndex)
                        {
                            _plantItems.RemoveAt(draggedIndex);
                            _plantItems.RemoveAt(targetIndex);
                            
                            // Réinsérer dans l'ordre inverse
                            _plantItems.Insert(targetIndex, draggedItem_copy);
                            _plantItems.Insert(draggedIndex, targetItem_copy);
                        }
                        else
                        {
                            _plantItems.RemoveAt(targetIndex);
                            _plantItems.RemoveAt(draggedIndex);
                            
                            // Réinsérer dans l'ordre inverse
                            _plantItems.Insert(draggedIndex, targetItem_copy);
                            _plantItems.Insert(targetIndex, draggedItem_copy);
                        }
                        
                        // Mettre à jour les favoris (le premier est toujours le favori)
                        for (int i = 0; i < _plantItems.Count; i++)
                        {
                            _plantItems[i].IsFavorite = i == 0;
                        }
                        
                        // Notifier le contrôleur du changement d'ordre
                        var orderedNames = _plantItems.Select(p => p.Name).ToList();
                        ItemReordered?.Invoke(orderedNames);
                        
                        System.Diagnostics.Debug.WriteLine($"[Drop] Nouvel ordre: {string.Join(", ", orderedNames)}");
                        ShowBanner(false, $"« {draggedItem_copy.Name} » ↔ « {targetItem_copy.Name} ». {_plantItems[0].Name} est le favori.");
                    }
                }
            }
        }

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
            var suggestions = ALL_PLANTS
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
                
                // Ajouter la plante
                AddRequested?.Invoke(selectedPlant);
                ShowSelection(selectedPlant);
            }
        }

        // Validation manuelle (Enter)
        private void OnSearchCompleted(object? sender, EventArgs e)
        {
            var text = SearchBar?.Text?.Trim();
            if (string.IsNullOrWhiteSpace(text)) return;

            // Chercher une correspondance exacte
            var exactMatch = ALL_PLANTS.FirstOrDefault(p => 
                p.Equals(text, StringComparison.OrdinalIgnoreCase));

            if (exactMatch != null)
            {
                AddRequested?.Invoke(exactMatch);
                ShowSelection(exactMatch);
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
            // Ne pas ouvrir les infos en mode édition
            if (_isEditMode) return;
            
            if (e.Parameter is string plantName)
            {
                ItemInfoRequested?.Invoke(plantName);
            }
        }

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
                ItemInfoRequested?.Invoke(title);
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
