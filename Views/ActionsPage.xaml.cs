namespace zbeubarium_app.Views;

public partial class ActionsPage : ContentPage
{
	public ActionsPage()
	{
		InitializeComponent();
        Shell.SetNavBarIsVisible(this, true);
        NavigationPage.SetHasNavigationBar(this, true);
        Shell.SetTabBarIsVisible(this, false);
    }

    async void OnNavTapped(object? sender, TappedEventArgs e)
    {
        var route = e?.Parameter?.ToString();
        if (string.IsNullOrWhiteSpace(route)) return;
        if (route.Equals("actions", StringComparison.OrdinalIgnoreCase)) return; // déjà ici

        // Si la page est déclarée comme ShellContent (dans AppShell.xaml), il faut utiliser une route ABSOLUE :
        await Shell.Current.GoToAsync($"///{route}");
    }
}