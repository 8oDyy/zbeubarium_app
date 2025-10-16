using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using zbeubarium_app.Models;

namespace zbeubarium_app.Services
{
    public class AzureApiService
    {
        private readonly HttpClient _http;
        private readonly AuthService _authService;

        private static readonly JsonSerializerOptions _json = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public AzureApiService(HttpClient httpClient, AuthService authService)
        {
            _http = httpClient;
            _authService = authService;
        }

        /// <summary>
        /// Ajoute le token admin dans les headers (requis pour tous les endpoints)
        /// </summary>
        private async Task AddAuthHeaderAsync()
        {
            _http.DefaultRequestHeaders.Remove("Authorization");
            var token = await _authService.GetAdminTokenAsync();
            
            if (!string.IsNullOrEmpty(token))
            {
                _http.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                Log($"Authorization: Bearer token ajouté");
            }
            else
            {
                Log("⚠️ Token admin indisponible");
            }
        }


        private void Log(string message)
        {
            System.Diagnostics.Debug.WriteLine($"[AzureAPI] {message}");
        }


        // ===================== FAVORIS =====================

        public async Task<List<FavoriteItem>> GetFavoritesAsync(int userId)
        {
            await AddAuthHeaderAsync();
            var url = $"/getfavbyuserid?id_user={userId}";
            Log($"GET {url}");

            try
            {
                var resp = await _http.GetAsync(url);
                var txt = await resp.Content.ReadAsStringAsync();

                Log($"Response {(int)resp.StatusCode} {resp.ReasonPhrase}");
                Log($"Body: {txt}");

                if (!resp.IsSuccessStatusCode) return new List<FavoriteItem>();

                try
                {
                    var favs = JsonSerializer.Deserialize<List<FavoriteItem>>(txt, _json);
                    return favs ?? new List<FavoriteItem>();
                }
                catch
                {
                    var single = JsonSerializer.Deserialize<FavoriteItem>(txt, _json);
                    return single is null ? new List<FavoriteItem>() : new List<FavoriteItem> { single };
                }
            }
            catch (Exception ex)
            {
                Log($"❌ Exception: {ex.Message}");
                return new List<FavoriteItem>();
            }
        }

        public async Task<bool> AddFavoriteAsync(int userId, string nom, string description, string imageUrl)
        {
            await AddAuthHeaderAsync();
            var url = "/addfavoris";

            var body = new
            {
                id_user = userId,
                nom_plante = nom,
                description,
                image_url = imageUrl
            };

            var json = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            Log($"POST {url}");
            Log($"Body: {JsonSerializer.Serialize(body)}");

            try
            {
                var resp = await _http.PostAsync(url, json);
                var txt = await resp.Content.ReadAsStringAsync();

                Log($"Response {(int)resp.StatusCode} {resp.ReasonPhrase}");
                Log($"Body: {txt}");

                return resp.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Log($"❌ Exception: {ex.Message}");
                return false;
            }
        }



        public async Task<bool> DeleteFavoriteAsync(int idFavori)
        {
            await AddAuthHeaderAsync();
            var url = "/deletefavoris";
            var body = new { id_favori = idFavori };
            var json = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            Log($"DELETE {url}");
            Log($"Body: {JsonSerializer.Serialize(body)}");

            try
            {
                var req = new HttpRequestMessage(HttpMethod.Delete, url) { Content = json };
                var resp = await _http.SendAsync(req);
                var txt = await resp.Content.ReadAsStringAsync();

                Log($"Response {(int)resp.StatusCode} {resp.ReasonPhrase}");
                Log($"Body: {txt}");

                return resp.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Log($"❌ Exception: {ex.Message}");
                return false;
            }
        }


        public async Task<FavoriteItem?> GetCurrentFavoriteAsync(int userId)
        {
            await AddAuthHeaderAsync();
            var url = $"/getfavbyuserid?id_user={userId}";
            var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode) return null;

            var content = await response.Content.ReadAsStringAsync();

            try
            {
                var favs = JsonSerializer.Deserialize<List<FavoriteItem>>(content, _json);
                return favs?.FirstOrDefault();
            }
            catch
            {
                return null;
            }
        }

        // ===================== GESTION DU PROFIL =====================

        public async Task<bool> UpdateUsernameAsync(int userId, string newUsername)
        {
            await AddAuthHeaderAsync();
            var url = "/modifierlogin";

            // Récupérer d'abord les infos actuelles pour garder password et email
            var currentPassword = Preferences.Get("password", "");
            var currentEmail = Preferences.Get("email", "");

            var body = new
            {
                id_user = userId,
                username = newUsername,
                password = currentPassword,
                email = currentEmail
            };

            var json = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            Log($"PUT {url}");
            Log($"Body: {JsonSerializer.Serialize(body)}");

            try
            {
                var req = new HttpRequestMessage(HttpMethod.Put, url) { Content = json };
                var resp = await _http.SendAsync(req);
                var txt = await resp.Content.ReadAsStringAsync();

                Log($"Response {(int)resp.StatusCode} {resp.ReasonPhrase}");
                Log($"Body: {txt}");

                if (resp.IsSuccessStatusCode)
                {
                    // Mettre à jour le username stocké
                    Preferences.Set("username", newUsername);
                }

                return resp.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Log($"❌ Exception: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> UpdateEmailAsync(int userId, string newEmail)
        {
            await AddAuthHeaderAsync();
            var url = "/modifierlogin";

            // Récupérer d'abord les infos actuelles pour garder password et username
            var currentPassword = Preferences.Get("password", "");
            var currentUsername = Preferences.Get("username", "");

            var body = new
            {
                id_user = userId,
                username = currentUsername,
                password = currentPassword,
                email = newEmail
            };

            var json = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            Log($"PUT {url}");
            Log($"Body: {JsonSerializer.Serialize(body)}");

            try
            {
                var req = new HttpRequestMessage(HttpMethod.Put, url) { Content = json };
                var resp = await _http.SendAsync(req);
                var txt = await resp.Content.ReadAsStringAsync();

                Log($"Response {(int)resp.StatusCode} {resp.ReasonPhrase}");
                Log($"Body: {txt}");

                if (resp.IsSuccessStatusCode)
                {
                    // Mettre à jour l'email stocké
                    Preferences.Set("email", newEmail);
                    Preferences.Set("user_email", newEmail);
                }

                return resp.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Log($"❌ Exception: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> UpdatePasswordAsync(int userId, string currentPassword, string newPassword)
        {
            await AddAuthHeaderAsync();
            var url = "/modifierlogin";

            // Récupérer d'abord les infos actuelles pour garder username et email
            var currentUsername = Preferences.Get("username", "");
            var currentEmail = Preferences.Get("email", "");

            var body = new
            {
                id_user = userId,
                username = currentUsername,
                password = newPassword,
                email = currentEmail
            };

            var json = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            Log($"PUT {url}");
            Log($"Body: {JsonSerializer.Serialize(body)}");

            try
            {
                var req = new HttpRequestMessage(HttpMethod.Put, url) { Content = json };
                var resp = await _http.SendAsync(req);
                var txt = await resp.Content.ReadAsStringAsync();

                Log($"Response {(int)resp.StatusCode} {resp.ReasonPhrase}");
                Log($"Body: {txt}");

                if (resp.IsSuccessStatusCode)
                {
                    // Mettre à jour le mot de passe stocké
                    Preferences.Set("password", newPassword);
                }

                return resp.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Log($"❌ Exception: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeleteAccountAsync(int userId, string password)
        {
            await AddAuthHeaderAsync();
            var url = "/deletelogin";

            var body = new
            {
                id_user = userId
            };

            var json = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            Log($"DELETE {url}");
            Log($"Body: {JsonSerializer.Serialize(body)}");

            try
            {
                var req = new HttpRequestMessage(HttpMethod.Delete, url) { Content = json };
                var resp = await _http.SendAsync(req);
                var txt = await resp.Content.ReadAsStringAsync();

                Log($"Response {(int)resp.StatusCode} {resp.ReasonPhrase}");
                Log($"Body: {txt}");

                return resp.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Log($"❌ Exception: {ex.Message}");
                return false;
            }
        }
    }

    // Modèle pour les favoris renvoyés par l'API
    public class FavoriteItem
    {
        [System.Text.Json.Serialization.JsonPropertyName("id_favori")]
        public int Id_Favori { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("id_user")]
        public int Id_User { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("nom_plante")]
        public string Nom_Plante { get; set; } = string.Empty;
        
        [System.Text.Json.Serialization.JsonPropertyName("description")]
        public string? Description { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("image_url")]
        public string? Image_Url { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("date_ajout")]
        public string? Date_Ajout { get; set; }
    }

    public class ApiBoolResponse
    {
        [System.Text.Json.Serialization.JsonPropertyName("success")]
        public bool Success { get; set; }
    }

}
