using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using zbeubarium_app.Controllers;

namespace zbeubarium_app.Views
{
    public partial class CulturePage : ContentPage
    {
        // événements pour le contrôleur
        public event Action<string>? AddRequested;
        public event Action? RemoveRequested;
        public event Action? FavoriteRequested; // bouton étoile global

        // événements par item
        public event Action<string>? ItemFavoriteRequested;
        public event Action<string>? ItemDeleteRequested;

        private CultureController? _controller;
        private bool _isAttached = false;

        public CulturePage()
        {
            InitializeComponent();
            Shell.SetNavBarIsVisible(this, true);
            NavigationPage.SetHasNavigationBar(this, true);
            Shell.SetTabBarIsVisible(this, false);
        }

        // === Boutons ronds ===
        async void OnAddClicked(object? sender, EventArgs e)
        {
            // Animation de rebond
            await AddButton.ScaleTo(0.85, 80, Easing.CubicOut);
            await AddButton.ScaleTo(1.0, 150, Easing.BounceOut);

            // Fenêtre de saisie
            var name = await DisplayPromptAsync(
                "Nouvel élément",
                "Entrez le nom de l’élément :",
                accept: "Ajouter",
                cancel: "Annuler",
                placeholder: "exemple",
                maxLength: 50,
                keyboard: Keyboard.Text);

            if (!string.IsNullOrWhiteSpace(name))
                AddRequested?.Invoke(name.Trim());
        }


        void OnRemoveClicked(object? sender, EventArgs e) => RemoveRequested?.Invoke();
        void OnFavoriteClicked(object? sender, EventArgs e) => FavoriteRequested?.Invoke();

        async void OnInfoClicked(object? sender, EventArgs e)
            => await DisplayAlert("Info", "À définir…", "OK");

        // === Rendu de la liste ===
        public void Render(IEnumerable<string> items)
        {
            ItemsHost.Children.Clear();

            foreach (var title in items)
            {
                var name = string.IsNullOrWhiteSpace(title) ? "exemple" : title;
                ItemsHost.Children.Add(BuildItemRow(name));
            }
        }

        // === Barre de navigation basse ===
        async void OnNavTapped(object? sender, TappedEventArgs e)
        {
            var route = e?.Parameter?.ToString();
            if (string.IsNullOrWhiteSpace(route)) return;
            if (route.Equals("culture", StringComparison.OrdinalIgnoreCase)) return;
            await Shell.Current.GoToAsync($"///{route}");
        }

        // === Cycle de vie ===
        protected override void OnAppearing()
        {
            base.OnAppearing();

            Shell.SetNavBarIsVisible(this, true);
            NavigationPage.SetHasNavigationBar(this, true);
            Shell.SetTabBarIsVisible(this, false);

            if (_controller == null)
                _controller = new CultureController();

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

        // === Construction d’un item cliquable ===
        View BuildItemRow(string title)
        {
            // vignette
            var thumb = new Border
            {
                BackgroundColor = Color.FromArgb("#FFFFFF55"),
                StrokeThickness = 0,
                WidthRequest = 36,
                HeightRequest = 36,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
                Content = new Label
                {
                    Text = "(img)",
                    FontSize = 10,
                    TextColor = Color.FromArgb("#4B5563"),
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalTextAlignment = TextAlignment.Center
                }
            };

            // titre
            var titleLbl = new Label
            {
                Text = title,
                FontSize = 22,
                TextColor = Color.FromArgb("#1F2937"),
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            };

            // anneau décoratif
            var ring = new Border
            {
                BackgroundColor = Colors.Transparent,
                Stroke = Color.FromArgb("#FFC18F"),
                StrokeThickness = 8,
                StrokeShape = new Ellipse()
            };

            var ringHost = new Grid
            {
                WidthRequest = 40,
                HeightRequest = 40,
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Center
            };
            ringHost.Add(ring);

            // ligne
            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(12),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                VerticalOptions = LayoutOptions.Center
            };
            row.Add(thumb, 0, 0);
            row.Add(titleLbl, 2, 0);
            row.Add(ringHost, 3, 0);

            // container cliquable
            Style? style = null;
            if (Resources.TryGetValue("ListItemBorder", out var s) && s is Style st)
                style = st;

            var clickable = new Border { Style = style, Content = row, BindingContext = title };

            // animation + menu contextuel
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (s, e) =>
            {
                await clickable.ScaleTo(0.97, 90, Easing.CubicOut);
                await clickable.ScaleTo(1.0, 90, Easing.CubicOut);

                var t = (string)(clickable.BindingContext ?? title);
                await HandleItemTapAsync(t);
            };
            clickable.GestureRecognizers.Add(tap);

            return clickable;
        }

        // === Menu d’actions ===
        async Task HandleItemTapAsync(string title)
        {
            var choice = await DisplayActionSheet(
                title,
                "Annuler",
                null,
                "★ Mettre en favori",
                "🗑 Supprimer");

            if (choice == null) return;

            if (choice.StartsWith("★"))
            {
                ItemFavoriteRequested?.Invoke(title);
            }
            else if (choice.StartsWith("🗑"))
            {
                var confirm = await DisplayAlert("Supprimer",
                    $"Supprimer « {title} » du terrarium ?",
                    "Oui", "Non");

                if (confirm)
                    ItemDeleteRequested?.Invoke(title);
            }
        }
    }
}
