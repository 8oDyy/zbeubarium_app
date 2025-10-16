using System.Text.RegularExpressions;
using zbeubarium_app.Controllers;

namespace zbeubarium_app.Views;

public partial class RegisterPage : ContentPage
{
    private readonly AuthController _controller;

    // Événement pour le controller
    public event Func<string, string, string, Task>? RegisterRequested;

    public RegisterPage(AuthController controller)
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

    // Validation en temps réel
    private void OnUsernameChanged(object sender, TextChangedEventArgs e)
    {
        var username = e.NewTextValue?.Trim() ?? string.Empty;
        
        if (string.IsNullOrWhiteSpace(username))
        {
            UsernameErrorLabel.IsVisible = false;
        }
        else if (username.Length < 3)
        {
            UsernameErrorLabel.Text = "Minimum 3 caractères";
            UsernameErrorLabel.IsVisible = true;
        }
        else if (username.Length > 50)
        {
            UsernameErrorLabel.Text = "Maximum 50 caractères";
            UsernameErrorLabel.IsVisible = true;
        }
        else if (!Regex.IsMatch(username, @"^[a-zA-Z0-9_]+$"))
        {
            UsernameErrorLabel.Text = "Lettres, chiffres et _ uniquement";
            UsernameErrorLabel.IsVisible = true;
        }
        else
        {
            UsernameErrorLabel.IsVisible = false;
        }
    }

    private void OnEmailChanged(object sender, TextChangedEventArgs e)
    {
        var email = e.NewTextValue?.Trim() ?? string.Empty;
        
        if (string.IsNullOrWhiteSpace(email))
        {
            EmailErrorLabel.IsVisible = false;
        }
        else if (!IsValidEmail(email))
        {
            EmailErrorLabel.Text = "Email invalide";
            EmailErrorLabel.IsVisible = true;
        }
        else
        {
            EmailErrorLabel.IsVisible = false;
        }
    }

    private void OnPasswordChanged(object sender, TextChangedEventArgs e)
    {
        var password = e.NewTextValue ?? string.Empty;
        
        if (string.IsNullOrWhiteSpace(password))
        {
            PasswordErrorLabel.IsVisible = false;
        }
        else if (password.Length < 6)
        {
            PasswordErrorLabel.Text = "Minimum 6 caractères";
            PasswordErrorLabel.IsVisible = true;
        }
        else if (password.Length > 100)
        {
            PasswordErrorLabel.Text = "Maximum 100 caractères";
            PasswordErrorLabel.IsVisible = true;
        }
        else
        {
            PasswordErrorLabel.IsVisible = false;
        }

        // Vérifier aussi la confirmation si elle existe
        if (!string.IsNullOrEmpty(ConfirmPasswordEntry.Text))
        {
            OnConfirmPasswordChanged(sender, new TextChangedEventArgs(string.Empty, ConfirmPasswordEntry.Text));
        }
    }

    private void OnConfirmPasswordChanged(object sender, TextChangedEventArgs e)
    {
        var confirmPassword = e.NewTextValue ?? string.Empty;
        var password = PasswordEntry.Text ?? string.Empty;
        
        if (string.IsNullOrWhiteSpace(confirmPassword))
        {
            ConfirmPasswordErrorLabel.IsVisible = false;
        }
        else if (confirmPassword != password)
        {
            ConfirmPasswordErrorLabel.Text = "Les mots de passe ne correspondent pas";
            ConfirmPasswordErrorLabel.IsVisible = true;
        }
        else
        {
            ConfirmPasswordErrorLabel.IsVisible = false;
        }
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        var username = UsernameEntry.Text?.Trim() ?? string.Empty;
        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        var password = PasswordEntry.Text ?? string.Empty;
        var confirmPassword = ConfirmPasswordEntry.Text ?? string.Empty;

        // Validation finale
        if (!ValidateForm(username, email, password, confirmPassword))
        {
            return;
        }

        // Déclencher l'événement pour le controller
        if (RegisterRequested != null)
        {
            await RegisterRequested.Invoke(username, email, password);
        }
    }

    private bool ValidateForm(string username, string email, string password, string confirmPassword)
    {
        // Username
        if (string.IsNullOrWhiteSpace(username))
        {
            ShowError("Le nom d'utilisateur est requis");
            return false;
        }
        if (username.Length < 3 || username.Length > 50)
        {
            ShowError("Le nom d'utilisateur doit contenir entre 3 et 50 caractères");
            return false;
        }
        if (!Regex.IsMatch(username, @"^[a-zA-Z0-9_]+$"))
        {
            ShowError("Le nom d'utilisateur ne peut contenir que des lettres, chiffres et _");
            return false;
        }

        // Email
        if (string.IsNullOrWhiteSpace(email))
        {
            ShowError("L'email est requis");
            return false;
        }
        if (!IsValidEmail(email))
        {
            ShowError("L'email n'est pas valide");
            return false;
        }

        // Password
        if (string.IsNullOrWhiteSpace(password))
        {
            ShowError("Le mot de passe est requis");
            return false;
        }
        if (password.Length < 6)
        {
            ShowError("Le mot de passe doit contenir au moins 6 caractères");
            return false;
        }

        // Confirm Password
        if (password != confirmPassword)
        {
            ShowError("Les mots de passe ne correspondent pas");
            return false;
        }

        return true;
    }

    private bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    private async void OnLoginTapped(object sender, EventArgs e)
    {
        // Retour à la page de login
        await Navigation.PopAsync();
    }

    // Méthodes appelées par le controller
    public void SetLoading(bool isLoading)
    {
        LoadingIndicator.IsRunning = isLoading;
        LoadingIndicator.IsVisible = isLoading;
        RegisterButton.IsEnabled = !isLoading;
        RegisterButton.Opacity = isLoading ? 0.5 : 1.0;
        UsernameEntry.IsEnabled = !isLoading;
        EmailEntry.IsEnabled = !isLoading;
        PasswordEntry.IsEnabled = !isLoading;
        ConfirmPasswordEntry.IsEnabled = !isLoading;
        ErrorLabel.IsVisible = false;
        SuccessLabel.IsVisible = false;
    }

    public async Task ShowErrorAsync(string message)
    {
        ErrorLabel.IsVisible = true;
        SuccessLabel.IsVisible = false;
        
        try
        {
            var duration = TimeSpan.FromMilliseconds(100);
            Vibration.Default.Vibrate(duration);
        }
        catch
        {
            // Vibration non supportée
        }

        await Task.Delay(5000);
        ErrorLabel.IsVisible = false;
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
        SuccessLabel.IsVisible = false;
    }

    public async Task ShowSuccessAsync(string message)
    {
        SuccessLabel.Text = message;
        SuccessLabel.IsVisible = true;
        ErrorLabel.IsVisible = false;
        
        await Task.Delay(2000);
    }

    public async Task NavigateToLoginAsync()
    {
        await Navigation.PopAsync();
    }
}
