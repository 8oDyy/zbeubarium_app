using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using System;
using System.Collections.Generic;
using zbeubarium_app.Controllers; // using de Culture.Controller

namespace zbeubarium_app.Views;

public partial class CulturePage : ContentPage
{
    // events qui viennent du Views
    public event Action<string>? AddRequested;
    public event Action? RemoveRequested;

    private CultureController? _controller; // controller branché à l'apparition

    public CulturePage()
    {
        InitializeComponent();
    }

    // controller forme la liste

    // >>> AJOUT : événement que le contrôleur écoute quand l’utilisateur tape sur ★
    public event Action? FavoriteRequested;

    // Handler du tap sur ★ -> on *notifie* juste le contrôleur
    void OnFavoriteTapped(object? sender, TappedEventArgs e)
        => FavoriteRequested?.Invoke();

    // La vue fournit à la demande une UI pour choisir un favori
    public Task<string?> PickFavoriteAsync(IEnumerable<string> items)
    {
        // DisplayActionSheet renvoie le libellé choisi ou null si “Annuler”
        return DisplayActionSheet("Choisir un favori", "Annuler", null, items.ToArray());
    }
    public void Render(IEnumerable<string> items)
    {
        ItemsHost.Children.Clear();
        foreach (var title in items)
            ItemsHost.Children.Add(BuildItemRow(string.IsNullOrWhiteSpace(title) ? "exemple" : title));
    }

    // fenêtre d'ajout de l'item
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

    // met/enlève le controller
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_controller == null)
        {
            _controller = new CultureController();
            _controller.Attach(this); // s'abonne et pousse l'état initial
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _controller?.Detach(this); // se désabonne proprement
    }

    // === construction de l'item ===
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

        // applique le style
        Style? style = null;
        if (Resources.TryGetValue("ListItemBorder", out var s) && s is Style st) style = st;

        return new Border { Style = style, Content = row };
    }
}
