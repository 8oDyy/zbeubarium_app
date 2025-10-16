using zbeubarium_app.Controllers;

namespace zbeubarium_app.Views;

public partial class LoginPage : ContentPage
{
    private readonly AuthController _controller;

    // Événement pour le controller
    public event Func<string, string, Task>? LoginRequested;

    public LoginPage(AuthController controller)
    {
        InitializeComponent();
        _controller = controller;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _controller.Attach(this);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _controller.Detach(this);
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        var username = UsernameEntry.Text?.Trim() ?? string.Empty;
        var password = PasswordEntry.Text ?? string.Empty;

        // Déclencher l'événement pour le controller
        if (LoginRequested != null)
        {
            await LoginRequested.Invoke(username, password);
        }
    }

    private async void OnRegisterTapped(object sender, EventArgs e)
    {
        // Naviguer vers la page d'inscription
        var registerPage = new RegisterPage(_controller);
        await Navigation.PushAsync(registerPage);
    }

    // Méthodes appelées par le controller
    public void SetLoading(bool isLoading)
    {
        LoadingIndicator.IsRunning = isLoading;
        LoadingIndicator.IsVisible = isLoading;
        LoginButton.IsEnabled = !isLoading;
        LoginButton.Opacity = isLoading ? 0.5 : 1.0;
        UsernameEntry.IsEnabled = !isLoading;
        PasswordEntry.IsEnabled = !isLoading;
        ErrorLabel.IsVisible = false;
    }

    public async Task ShowErrorAsync(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
        
        // Faire vibrer légèrement (optionnel)
        try
        {
            var duration = TimeSpan.FromMilliseconds(100);
            Vibration.Default.Vibrate(duration);
        }
        catch
        {
            // Vibration non supportée sur cette plateforme
        }

        await Task.Delay(3000);
        ErrorLabel.IsVisible = false;
    }

    public async Task NavigateToMainAppAsync()
    {
        // Navigation vers l'AppShell (application principale)
        Application.Current!.MainPage = new AppShell();
    }
}
