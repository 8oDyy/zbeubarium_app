using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using zbeubarium_app.Models;

namespace zbeubarium_app.Services;

public class AuthService
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;

    // Token ADMIN (recréé à chaque lancement de l'app)
    private string? _adminToken;

    public AuthService(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _baseUrl = httpClient.BaseAddress?.ToString().TrimEnd('/') ?? Secret.MqttHost;

        // Initialiser le token admin au démarrage
        _ = InitializeAdminTokenAsync();
    }

    /// <summary>
    /// Initialise le token admin au démarrage de l'application
    /// </summary>
    private async Task InitializeAdminTokenAsync()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[Auth] Initialisation du token admin...");
            _adminToken = await GetAdminTokenAsync();
            System.Diagnostics.Debug.WriteLine($"[Auth] ✅ Token admin obtenu: {_adminToken?[..20]}...");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Auth] ❌ Erreur initialisation token admin: {ex.Message}");
        }
    }

    /// <summary>
    /// Obtient le token admin en appelant POST /login avec admin/admin
    /// Utilisé par AuthService et AzureApiService
    /// </summary>
    public async Task<string?> GetAdminTokenAsync()
    {
        if (!string.IsNullOrEmpty(_adminToken))
            return _adminToken;

        try
        {
            var loginRequest = new { username = "admin", password = "admin" };
            var json = new StringContent(
                JsonSerializer.Serialize(loginRequest),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync($"{_baseUrl}/login", json);
            var responseText = await response.Content.ReadAsStringAsync();

            System.Diagnostics.Debug.WriteLine($"[Auth] POST /login → {(int)response.StatusCode}");
            System.Diagnostics.Debug.WriteLine($"[Auth] Response: {responseText}");

            if (!response.IsSuccessStatusCode)
                return null;

            var result = JsonSerializer.Deserialize<AdminLoginResponse>(responseText, 
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            _adminToken = result?.Token;
            return _adminToken;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Auth] ❌ GetAdminToken error: {ex.Message}");
            return null;
        }
    }

    // ============================
    // LOGIN UTILISATEUR
    // ============================
    /// <summary>
    /// Vérifie les identifiants utilisateur en comparant avec /getalllogin
    /// </summary>
    public async Task<LoginResponse> LoginAsync(string username, string password)
    {
        try
        {
            username = username?.Trim() ?? string.Empty;
            password = password ?? string.Empty;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                return new LoginResponse { Success = false, Message = "Identifiants requis" };
            }

            System.Diagnostics.Debug.WriteLine($"[Auth] Tentative login pour '{username}'");

            // Obtenir le token admin
            var token = await GetAdminTokenAsync();
            if (string.IsNullOrEmpty(token))
            {
                return new LoginResponse { Success = false, Message = "Erreur serveur: token admin indisponible" };
            }

            // Récupérer tous les utilisateurs
            var req = new HttpRequestMessage(HttpMethod.Get, $"{_baseUrl}/getalllogin");
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            
            var response = await _httpClient.SendAsync(req);
            var responseText = await response.Content.ReadAsStringAsync();

            System.Diagnostics.Debug.WriteLine($"[Auth] GET /getalllogin → {(int)response.StatusCode}");
            System.Diagnostics.Debug.WriteLine($"[Auth] Response: {responseText}");

            if (!response.IsSuccessStatusCode)
            {
                return new LoginResponse { Success = false, Message = "Erreur serveur" };
            }

            // Parser les utilisateurs
            var users = JsonSerializer.Deserialize<List<ApiUser>>(responseText, 
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();

            // Chercher l'utilisateur par username ou email
            var user = users.FirstOrDefault(u => 
                u.Username.Equals(username, StringComparison.OrdinalIgnoreCase) ||
                (u.Email?.Equals(username, StringComparison.OrdinalIgnoreCase) ?? false));

            if (user == null)
            {
                System.Diagnostics.Debug.WriteLine($"[Auth] ❌ Utilisateur '{username}' non trouvé");
                return new LoginResponse { Success = false, Message = "Identifiants incorrects" };
            }

            // Vérifier le mot de passe (comparaison locale)
            // Note: Si ton API stocke les mots de passe hashés, il faudra adapter cette logique
            if (!user.Password.Equals(password))
            {
                System.Diagnostics.Debug.WriteLine($"[Auth] ❌ Mot de passe incorrect pour '{username}'");
                return new LoginResponse { Success = false, Message = "Identifiants incorrects" };
            }

            // Login réussi - stocker les infos utilisateur
            Preferences.Set("user_id", user.Id_User.ToString());
            Preferences.Set("username", user.Username);
            Preferences.Set("user_email", user.Email ?? "");
            Preferences.Set("password", password); // Stocker le mot de passe pour les modifications futures
            Preferences.Set("email", user.Email ?? ""); // Aussi avec la clé "email" pour cohérence
            Preferences.Set("is_logged_in", true); // Marquer comme connecté

            System.Diagnostics.Debug.WriteLine($"[Auth] ✅ Login réussi pour '{user.Username}' (ID: {user.Id_User})");

            return new LoginResponse
            {
                Success = true,
                Message = "Connexion réussie",
                User = new User
                {
                    Id = user.Id_User,
                    Username = user.Username,
                    Email = user.Email ?? ""
                }
            };
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Auth] ❌ Exception: {ex.Message}");
            return new LoginResponse { Success = false, Message = $"Erreur: {ex.Message}" };
        }
    }

    // ============================
    // REGISTER (via token admin)
    // ============================
    /// <summary>
    /// Crée un nouvel utilisateur via POST /addlogin
    /// </summary>
    public async Task<RegisterResponse> RegisterAsync(string username, string email, string password)
    {
        try
        {
            username = username?.Trim() ?? string.Empty;
            email = email?.Trim() ?? string.Empty;
            password = password ?? string.Empty;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                return new RegisterResponse { Success = false, Message = "Tous les champs sont requis" };
            }

            System.Diagnostics.Debug.WriteLine($"[Auth] Tentative register pour '{username}' / '{email}'");

            // Obtenir le token admin
            var token = await GetAdminTokenAsync();
            if (string.IsNullOrEmpty(token))
            {
                return new RegisterResponse { Success = false, Message = "Erreur serveur: token admin indisponible" };
            }

            // Créer la requête
            var registerRequest = new
            {
                username = username,
                password = password,
                email = email
            };

            var json = new StringContent(
                JsonSerializer.Serialize(registerRequest),
                Encoding.UTF8,
                "application/json");

            var request = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/addlogin");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            request.Content = json;

            System.Diagnostics.Debug.WriteLine($"[Auth] POST /addlogin avec token admin");

            var response = await _httpClient.SendAsync(request);
            var responseText = await response.Content.ReadAsStringAsync();

            System.Diagnostics.Debug.WriteLine($"[Auth] POST /addlogin → {(int)response.StatusCode}");
            System.Diagnostics.Debug.WriteLine($"[Auth] Response: {responseText}");

            if (!response.IsSuccessStatusCode)
            {
                return new RegisterResponse
                {
                    Success = false,
                    Message = $"Erreur lors de l'inscription: {response.StatusCode}"
                };
            }

            // Vérifier la réponse {"success": true}
            var result = JsonSerializer.Deserialize<RegisterApiResponse>(responseText,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (result?.Success == true)
            {
                System.Diagnostics.Debug.WriteLine($"[Auth] ✅ Inscription réussie pour '{username}'");

                return new RegisterResponse
                {
                    Success = true,
                    Message = "Inscription réussie ! Vous pouvez maintenant vous connecter.",
                    User = new User
                    {
                        Username = username,
                        Email = email
                    }
                };
            }
            else
            {
                return new RegisterResponse { Success = false, Message = "Erreur lors de l'inscription" };
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Auth] ❌ Register exception: {ex.Message}");
            return new RegisterResponse { Success = false, Message = $"Erreur: {ex.Message}" };
        }
    }

    public async Task<bool> ValidateTokenAsync(string token)
    {
        // Pas de validation serveur fournie → on vérifie juste qu'il existe
        return !string.IsNullOrEmpty(token);
    }
}
