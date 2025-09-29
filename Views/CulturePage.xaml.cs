using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using System;
using System.Collections.Generic;
using zbeubarium_app.Controllers; // CultureController

namespace zbeubarium_app.Views;

public partial class CulturePage : ContentPage
{
    // Events levés par la vue
    public event Action<string>? AddRequested;
    public event Action? RemoveRequested;

    private CultureController? _controller; // contrôleur branché à l’apparition

    public CulturePage()
    {
        InitializeComponent();
    }

    // OnAppearing UNIQUE
    protected override void OnAppearing()
    {
        base.OnAppearing();

        // 1) surligner l’onglet "culture"
        SetSelected("culture");

        // 2) attacher le contrôleur et rendre l’état initial
        if (_controller == null)
        {
            _controller = new CultureController();
            _controller.Attach(this); // s'abonne et pousse l'état initial via Render(...)
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _controller?.Detach(this); // se désabonne proprement
    }

    // Navigation barre (tap sur les pills)
    async void OnNavTapped(object? sender, TappedEventArgs e)
    {
        if (e?.Parameter is not string route) return;
        SetSelected(route);                         // feedback visuel immédiat
        await Shell.Current.GoToAsync($"//{route}");
    }

    void SetSelected(string route)
    {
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

    // API de rendu appelée par le contrôleur
    public void Render(IEnumerable<string> items)
    {
        ItemsHost.Children.Clear();
        foreach (var title in items)
            ItemsHost.Children.Add(BuildItemRow(string.IsNullOrWhiteSpace(title) ? "exemple" : title));
    }

    // UI : demande de nom / suppression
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

    // Construction d'un item visuel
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
        if (Resources.TryGetValue("ListItemBorder", out var s) && s is Style st) style = st;

        return new Border { Style = style, Content = row };
    }
}