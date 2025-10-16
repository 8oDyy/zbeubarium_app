using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using zbeubarium_app.Models;

namespace zbeubarium_app.Services;

public class AuthService
{
    private readonly HttpClient _httpClient;
    private const string API_BASE_URL = "http://localhost:8080";
    private string? _cachedAdminToken;
    private DateTime _tokenExpiration;

    public AuthService()
    {
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
        
        // Initialiser le token admin au démarrage
        _ = InitializeAdminTokenAsync();
    }

    private async Task InitializeAdminTokenAsync()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[INIT] Initialisation du token admin au démarrage");
            await GetAdminTokenAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[INIT] Erreur lors de l'initialisation: {ex.Message}");
        }
    }

    public async Task<LoginResponse> LoginAsync(string username, string password)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"[LOGIN] Début connexion pour: {username}");
            
            // 1. D'abord, obtenir un token admin pour pouvoir appeler /getalllogin
            System.Diagnostics.Debug.WriteLine("[LOGIN] Récupération token admin...");
            var adminToken = await GetAdminTokenAsync();
            
            if (string.IsNullOrEmpty(adminToken))
            {
                System.Diagnostics.Debug.WriteLine("[LOGIN] ERREUR: Token admin vide");
                return new LoginResponse
                {
                    Success = false,
                    Message = "Erreur: Impossible d'obtenir le token admin"
                };
            }

            System.Diagnostics.Debug.WriteLine($"[LOGIN] Token admin obtenu: {adminToken.Substring(0, Math.Min(20, adminToken.Length))}...");

            // 2. Appeler GET /getalllogin avec le token Bearer
            System.Diagnostics.Debug.WriteLine("[LOGIN] Appel GET /getalllogin...");
            var request = new HttpRequestMessage(HttpMethod.Get, $"{API_BASE_URL}/getalllogin");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", adminToken);

            var response = await _httpClient.SendAsync(request);
            
            System.Diagnostics.Debug.WriteLine($"[LOGIN] Status /getalllogin: {response.StatusCode}");
            
            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                var users = JsonSerializer.Deserialize<List<ApiUser>>(responseContent, new JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true 
                });
                
                if (users != null)
                {
                    System.Diagnostics.Debug.WriteLine($"[LOGIN] Nombre d'utilisateurs reçus: {users.Count}");
                    
                    // 3. Chercher l'utilisateur avec username et password correspondants
                    var user = users.FirstOrDefault(u => 
                        u.Username.Equals(username, StringComparison.OrdinalIgnoreCase) && 
                        u.Password == password);
                    
                    if (user != null)
                    {
                        System.Diagnostics.Debug.WriteLine($"[LOGIN] Utilisateur trouvé: {user.Username}");
                        
                        // 4. Utilisateur trouvé ! Générer un token pour cette session
                        var userToken = $"user_token_{user.IdUser}_{DateTime.Now.Ticks}";
                        
                        return new LoginResponse
                        {
                            Success = true,
                            Message = "Connexion réussie",
                            Token = userToken,
                            User = new User
                            {
                                IdUser = user.IdUser,
                                Username = user.Username,
                                Email = user.Email,
                                CreationDate = DateTime.TryParse(user.DateCreation, out var date) ? date : DateTime.Now
                            }
                        };
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"[LOGIN] Utilisateur NON trouvé. Recherche: {username}");
                        System.Diagnostics.Debug.WriteLine($"[LOGIN] Utilisateurs disponibles: {string.Join(", ", users.Select(u => u.Username))}");
                        
                        return new LoginResponse
                        {
                            Success = false,
                            Message = "Identifiants incorrects"
                        };
                    }
                }
                
                return new LoginResponse 
                { 
                    Success = false, 
                    Message = "Erreur: Impossible de récupérer la liste des utilisateurs" 
                };
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                return new LoginResponse 
                { 
                    Success = false, 
                    Message = $"Erreur serveur: {response.StatusCode}"
                };
            }
        }
        catch (HttpRequestException ex)
        {
            return new LoginResponse 
            { 
                Success = false, 
                Message = $"Erreur de connexion: {ex.Message}" 
            };
        }
        catch (Exception ex)
        {
            return new LoginResponse 
            { 
                Success = false, 
                Message = $"Erreur inattendue: {ex.Message}" 
            };
        }
    }

    public async Task<RegisterResponse> RegisterAsync(string username, string email, string password)
    {
        try
        {
            // D'abord, se connecter avec un compte admin pour obtenir un token
            // IMPORTANT: Il faudrait avoir un compte admin configuré
            var adminToken = await GetAdminTokenAsync();
            
            if (string.IsNullOrEmpty(adminToken))
            {
                return new RegisterResponse
                {
                    Success = false,
                    Message = "Impossible d'obtenir le token admin pour l'inscription"
                };
            }

            // Utiliser POST /addlogin avec le token Bearer
            var registerRequest = new
            {
                username = username,
                password = password,
                email = email
            };

            var json = JsonSerializer.Serialize(registerRequest);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            // Ajouter le token Bearer dans les headers
            var request = new HttpRequestMessage(HttpMethod.Post, $"{API_BASE_URL}/addlogin");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", adminToken);
            request.Content = content;

            var response = await _httpClient.SendAsync(request);
            
            if (response.IsSuccessStatusCode)
            {
                return new RegisterResponse
                {
                    Success = true,
                    Message = "Inscription réussie",
                    User = new User
                    {
                        Username = username,
                        Email = email
                    }
                };
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                return new RegisterResponse 
                { 
                    Success = false, 
                    Message = $"Erreur lors de l'inscription: {response.StatusCode}"
                };
            }
        }
        catch (HttpRequestException ex)
        {
            return new RegisterResponse 
            { 
                Success = false, 
                Message = $"Erreur de connexion: {ex.Message}" 
            };
        }
        catch (Exception ex)
        {
            return new RegisterResponse 
            { 
                Success = false, 
                Message = $"Erreur inattendue: {ex.Message}" 
            };
        }
    }

    private async Task<string?> GetAdminTokenAsync()
    {
        try
        {
            // Vérifier si on a un token en cache et qu'il n'est pas expiré
            if (!string.IsNullOrEmpty(_cachedAdminToken) && DateTime.Now < _tokenExpiration)
            {
                System.Diagnostics.Debug.WriteLine("[ADMIN] Utilisation du token en cache");
                return _cachedAdminToken;
            }

            System.Diagnostics.Debug.WriteLine("[ADMIN] Récupération d'un nouveau token admin");
            
            // Se connecter avec le compte admin pour obtenir un token
            // IMPORTANT: Vous devez configurer ces credentials
            var loginRequest = new
            {
                username = "admin",
                password = "admin"
            };

            var json = JsonSerializer.Serialize(loginRequest);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync($"{API_BASE_URL}/login", content);
            
            System.Diagnostics.Debug.WriteLine($"[ADMIN] Status login admin: {response.StatusCode}");
            
            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"[ADMIN] Réponse: {responseContent.Substring(0, Math.Min(100, responseContent.Length))}");
                
                var loginResult = JsonSerializer.Deserialize<ApiLoginResponse>(responseContent, new JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true 
                });
                
                if (loginResult != null && !string.IsNullOrEmpty(loginResult.Token))
                {
                    // Mettre en cache le token pour 1 heure
                    _cachedAdminToken = loginResult.Token;
                    _tokenExpiration = DateTime.Now.AddHours(1);
                    
                    System.Diagnostics.Debug.WriteLine($"[ADMIN] Token obtenu et mis en cache");
                    return loginResult.Token;
                }
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"[ADMIN] ERREUR: {errorContent}");
            }
            
            return null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ADMIN] EXCEPTION: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> ValidateTokenAsync(string token)
    {
        // Pas de validation de token côté serveur pour cette API
        // On considère le token valide s'il existe
        return !string.IsNullOrEmpty(token);
    }
}
