using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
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
            var exactMatch = ALL_PLANTS.FirstOrDefault(p => 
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
