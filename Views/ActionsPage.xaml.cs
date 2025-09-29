using System;
using Microsoft.Maui.Controls;

namespace zbeubarium_app.Views;

public partial class ActionsPage : ContentPage
{
    public ActionsPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        SetSelected("actions");
    }

    async void OnNavTapped(object? sender, TappedEventArgs e)
    {
        if (e?.Parameter is not string route) return;
        SetSelected(route);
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
}