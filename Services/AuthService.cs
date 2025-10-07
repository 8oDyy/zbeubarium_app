using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using zbeubarium_app.Models;

namespace zbeubarium_app.Services;

public class AuthService
{
    private readonly HttpClient _httpClient;
    private const string API_BASE_URL = "https://cielprojet.alwaysdata.net";

    public AuthService()
    {
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
    }

    public async Task<LoginResponse> LoginAsync(string username, string password)
    {
        try
        {
            // Utiliser GET /getalllogin pour vérifier les credentials
            var response = await _httpClient.GetAsync($"{API_BASE_URL}/getalllogin");
            
            if (response.IsSuccessStatusCode)
            {
                // Lire le contenu brut pour débogage
                var content = await response.Content.ReadAsStringAsync();
                
                // Vérifier si c'est du JSON
                if (content.TrimStart().StartsWith("<"))
                {
                    return new LoginResponse
                    {
                        Success = false,
                        Message = $"L'API retourne du HTML au lieu de JSON. Vérifiez l'URL : {API_BASE_URL}/getalllogin"
                    };
                }
                
                var users = await response.Content.ReadFromJsonAsync<List<ApiUser>>();
                
                if (users != null)
                {
                    // Chercher l'utilisateur avec username et password correspondants
                    var user = users.FirstOrDefault(u => 
                        u.Username.Equals(username, StringComparison.OrdinalIgnoreCase) && 
                        u.Password == password);
                    
                    if (user != null)
                    {
                        return new LoginResponse
                        {
                            Success = true,
                            Message = "Connexion réussie",
                            User = new User
                            {
                                IdUser = user.IdUser,
                                Username = user.Username,
                                Email = user.Email,
                                CreationDate = DateTime.TryParse(user.DateCreation, out var date) ? date : DateTime.Now
                            },
                            Token = $"token_{user.IdUser}_{DateTime.Now.Ticks}" // Token simple
                        };
                    }
                    else
                    {
                        return new LoginResponse
                        {
                            Success = false,
                            Message = "Identifiants incorrects"
                        };
                    }
                }
                
                return new LoginResponse { Success = false, Message = "Erreur de désérialisation" };
            }
            else
            {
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
            // Utiliser POST /addlogin avec les paramètres dans l'URL
            var url = $"{API_BASE_URL}/addlogin?username={Uri.EscapeDataString(username)}&email={Uri.EscapeDataString(email)}&password={Uri.EscapeDataString(password)}";
            
            var response = await _httpClient.PostAsync(url, null);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ApiResponse>();
                
                if (result?.Success == true)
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
                    return new RegisterResponse
                    {
                        Success = false,
                        Message = result?.Error ?? "Erreur lors de l'inscription"
                    };
                }
            }
            else
            {
                var errorResult = await response.Content.ReadFromJsonAsync<ApiResponse>();
                return new RegisterResponse 
                { 
                    Success = false, 
                    Message = errorResult?.Error ?? $"Erreur serveur: {response.StatusCode}"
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

    public async Task<bool> ValidateTokenAsync(string token)
    {
        // Pas de validation de token côté serveur pour cette API
        // On considère le token valide s'il existe
        return !string.IsNullOrEmpty(token);
    }
}
