using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using zbeubarium_app.Controllers;

namespace zbeubarium_app.Views;

public partial class CulturePage : ContentPage
{
    // événements émis vers le contrôleur
    public event Action<string>? AddRequested;
    public event Action? RemoveRequested;
    public event Action? FavoriteRequested;

    private CultureController? _controller;
    private bool _isAttached = false; // état d’attachement

    public CulturePage()
    {
        InitializeComponent();

        // configuration de la barre de navigation
        Shell.SetNavBarIsVisible(this, true);
        NavigationPage.SetHasNavigationBar(this, true);
        Shell.SetTabBarIsVisible(this, false);
    }

    // === Handlers de la page ===
    async void OnAddTapped(object? sender, TappedEventArgs e)
    {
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

    void OnRemoveTapped(object? sender, TappedEventArgs e)
        => RemoveRequested?.Invoke();

    void OnFavoriteTapped(object? sender, TappedEventArgs e)
        => FavoriteRequested?.Invoke();

    public Task<string?> PickFavoriteAsync(IEnumerable<string> items)
        => DisplayActionSheet("Choisir un favori", "Annuler", null, items.ToArray());

    public void Render(IEnumerable<string> items)
    {
        ItemsHost.Children.Clear();
        foreach (var title in items)
            ItemsHost.Children.Add(BuildItemRow(string.IsNullOrWhiteSpace(title) ? "exemple" : title));
    }

    // === Navigation (barre du bas) ===
    async void OnNavTapped(object? sender, TappedEventArgs e)
    {
        var route = e?.Parameter?.ToString();
        if (string.IsNullOrWhiteSpace(route)) return;
        if (route.Equals("culture", StringComparison.OrdinalIgnoreCase)) return;

        // navigation absolue (si tu gardes les ShellContent)
        await Shell.Current.GoToAsync($"///{route}");
    }

    // === Cycle de vie ===
    protected override void OnAppearing()
    {
        base.OnAppearing();

        // garde la bonne configuration visuelle
        Shell.SetNavBarIsVisible(this, true);
        NavigationPage.SetHasNavigationBar(this, true);
        Shell.SetTabBarIsVisible(this, false);

        // crée le contrôleur si besoin
        if (_controller == null)
            _controller = new CultureController();

        // toujours ré-attacher les events
        if (!_isAttached)
        {
            _controller.Attach(this);
            _isAttached = true;
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        // se détache proprement
        if (_controller != null && _isAttached)
        {
            _controller.Detach(this);
            _isAttached = false;
        }
    }

    // === Construction d’un item ===
    View BuildItemRow(string title)
    {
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

        var titleLbl = new Label
        {
            Text = title,
            FontSize = 22,
            TextColor = Color.FromArgb("#1F2937"),
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };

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

        Style? style = null;
        if (Resources.TryGetValue("ListItemBorder", out var s) && s is Style st)
            style = st;

        return new Border { Style = style, Content = row };
    }
}
