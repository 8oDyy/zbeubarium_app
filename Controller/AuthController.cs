using zbeubarium_app.Models;
using zbeubarium_app.Services;
using zbeubarium_app.Views;

namespace zbeubarium_app.Controllers;

public class AuthController
{
    private readonly AuthService _authService;
    private LoginPage? _attachedLoginPage;
    private RegisterPage? _attachedRegisterPage;
    private Func<string, string, Task>? _loginHandler;
    private Func<string, string, string, Task>? _registerHandler;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    public void Attach(LoginPage page)
    {
        _loginHandler = async (username, password) =>
        {
            // Validation côté client
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                await page.ShowErrorAsync("Veuillez remplir tous les champs");
                return;
            }

            // Afficher le loading
            page.SetLoading(true);

            // Appel API
            var response = await _authService.LoginAsync(username, password);

            page.SetLoading(false);

            if (response.Success && response.User != null)
            {
                // Stocker les infos utilisateur de manière sécurisée
                await SecureStorage.SetAsync("user_id", response.User.IdUser.ToString());
                await SecureStorage.SetAsync("username", response.User.Username);
                await SecureStorage.SetAsync("email", response.User.Email);
                
                if (!string.IsNullOrEmpty(response.Token))
                {
                    await SecureStorage.SetAsync("auth_token", response.Token);
                }

                // Mettre à jour l'état global
                AppState.CurrentUser = response.User;

                // Naviguer vers l'application principale
                await page.NavigateToMainAppAsync();
            }
            else
            {
                await page.ShowErrorAsync(response.Message ?? "Identifiants incorrects");
            }
        };

        page.LoginRequested += _loginHandler;
        _attachedLoginPage = page;
    }

    public void Detach(LoginPage page)
    {
        if (_attachedLoginPage != page) return;

        if (_loginHandler != null)
        {
            page.LoginRequested -= _loginHandler;
        }

        _attachedLoginPage = null;
        _loginHandler = null;
    }

    public void Attach(RegisterPage page)
    {
        _registerHandler = async (username, email, password) =>
        {
            // Validation côté client
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                await page.ShowErrorAsync("Veuillez remplir tous les champs");
                return;
            }

            // Afficher le loading
            page.SetLoading(true);

            // Appel API
            var response = await _authService.RegisterAsync(username, email, password);

            page.SetLoading(false);

            if (response.Success)
            {
                // Afficher le message de succès
                await page.ShowSuccessAsync("Inscription réussie ! Redirection...");
                
                // Attendre un peu pour que l'utilisateur voie le message
                await Task.Delay(1500);
                
                // Retourner à la page de login
                await page.NavigateToLoginAsync();
            }
            else
            {
                await page.ShowErrorAsync(response.Message ?? "Erreur lors de l'inscription");
            }
        };

        page.RegisterRequested += _registerHandler;
        _attachedRegisterPage = page;
    }

    public void Detach(RegisterPage page)
    {
        if (_attachedRegisterPage != page) return;

        if (_registerHandler != null)
        {
            page.RegisterRequested -= _registerHandler;
        }

        _attachedRegisterPage = null;
        _registerHandler = null;
    }

    public async Task<bool> CheckExistingSessionAsync()
    {
        try
        {
            var token = await SecureStorage.GetAsync("auth_token");
            if (string.IsNullOrEmpty(token))
                return false;

            // Valider le token avec l'API
            var isValid = await _authService.ValidateTokenAsync(token);
            
            if (isValid)
            {
                // Restaurer l'utilisateur depuis le stockage sécurisé
                var userId = await SecureStorage.GetAsync("user_id");
                var username = await SecureStorage.GetAsync("username");
                var email = await SecureStorage.GetAsync("email");

                if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(username))
                {
                    AppState.CurrentUser = new User
                    {
                        IdUser = int.Parse(userId),
                        Username = username,
                        Email = email ?? string.Empty
                    };
                    return true;
                }
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    public async Task LogoutAsync()
    {
        SecureStorage.RemoveAll();
        AppState.CurrentUser = null;
    }
}
