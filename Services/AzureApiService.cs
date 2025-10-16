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
        private readonly string _baseUrl;

        private static readonly JsonSerializerOptions _json = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public AzureApiService()
        {
            _baseUrl = "http://20.199.83.120"; // ton IP Azure actuelle
            _http = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(15)
            };
        }

        private void AddAuthHeader()
        {
            _http.DefaultRequestHeaders.Remove("Authorization");
            var token = Preferences.Get("user_jwt", string.Empty);
            if (!string.IsNullOrEmpty(token))
            {
                _http.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                System.Diagnostics.Debug.WriteLine($"[AzureAPI] Authorization: Bearer {token.Split('.').Length} segments");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("[AzureAPI] ⚠️ Aucun user_jwt en Preferences");
            }
        }


        private void Log(string message)
        {
            System.Diagnostics.Debug.WriteLine($"[AzureAPI] {message}");
        }


        // ===================== FAVORIS =====================

        public async Task<List<FavoriteItem>> GetFavoritesAsync(int userId)
        {
            AddAuthHeader();
            var url = $"{_baseUrl}/getfavbyuserid?id_user={userId}";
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
            AddAuthHeader();
            var url = $"{_baseUrl}/addfavoris";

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
            AddAuthHeader();
            var url = $"{_baseUrl}/deletefavoris";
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
            AddAuthHeader();
            var url = $"{_baseUrl}/getfavbyuserid?id_user={userId}";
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
    }

    // Modèle pour les favoris renvoyés par l’API
    public class FavoriteItem
    {
        public int Id_Favori { get; set; }
        public int Id_User { get; set; }
        public string Nom_Plante { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Image_Url { get; set; }
        public DateTime? Date_Ajout { get; set; }
    }

    public class ApiBoolResponse
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
    }

}
