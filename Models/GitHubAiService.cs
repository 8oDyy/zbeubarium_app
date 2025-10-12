using Microsoft.Extensions.Configuration;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace zbeubarium_app.Services
{
    public class GitHubAiService
    {
        private readonly HttpClient _http;
        private readonly string _token;
        private const string DefaultModel = "gpt-4o-mini";

        private static readonly JsonSerializerOptions _jsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        public GitHubAiService(HttpClient http, IConfiguration? cfg = null)
        {
            _http = http;

            _token = Environment.GetEnvironmentVariable("GITHUB_TOKEN")
                     ?? cfg?["GitHub:Token"]
                     ?? throw new InvalidOperationException("GITHUB_TOKEN manquant.");

            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("zbeubarium-app/1.0");
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            if (_http.BaseAddress is null)
                _http.BaseAddress = new Uri("https://models.inference.ai.azure.com/");
        }

        public async Task<string> ChatAsync(string userMessage, string? model = null, CancellationToken ct = default)
        {
            var payload = new
            {
                model = model ?? DefaultModel,
                messages = new[]
                {
                    new { role = "system", content = "Tu es un assistant d’horticulture pour un terrarium (radis, humidité, température, luminosité). Réponds en **Markdown** concis, avec listes et titres quand utile." },
                    new { role = "user",   content = userMessage }
                }
            };

            var json = JsonSerializer.Serialize(payload, _jsonOpts);
            using var req = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };

            using var res = await _http.SendAsync(req, ct);
            var body = await res.Content.ReadAsStringAsync(ct);

            if (!res.IsSuccessStatusCode)
                throw new InvalidOperationException($"GitHub Models {(int)res.StatusCode} {res.ReasonPhrase}: {body}");

            // ✅ On extrait uniquement le texte utile
            using var doc = JsonDocument.Parse(body);
            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return content ?? string.Empty; // <- Markdown prêt à afficher
        }
    }
}