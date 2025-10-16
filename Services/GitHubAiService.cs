// Services/GitHubAiService.cs
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace zbeubarium_app.Services
{
    public sealed class GitHubAiService
    {
        private readonly HttpClient _http;
        private readonly string _token;
        private readonly string _model;
        private const string ApiVersion = "2024-05-01-preview";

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
                  ?? zbeubarium_app.Secrets.GitHubToken
                  ?? throw new InvalidOperationException("Aucun token GitHub trouvé.");

            _model = cfg?["GitHub:Model"] ?? "gpt-4o-mini";

            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("zbeubarium-app/1.0");
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            if (_http.BaseAddress is null)
                _http.BaseAddress = new Uri("https://models.inference.ai.azure.com/");
        }

        public async Task<string> ChatAsync(IEnumerable<ChatMessage> messages, double temperature = 0.7)
        {
            // Corps commun (GitHub Models attend 'model' dans le body)
            var payload = new
            {
                model = _model, // ex: "gpt-4o-mini"
                messages = messages.Select(m => new { role = m.Role, content = m.Text }),
                temperature
            };

            var json = JsonSerializer.Serialize(payload, _jsonOpts);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            // Essaye d'abord la route “preview”, puis la route standard OpenAI-compatible
            var tryUrls = new[]
            {
                new Uri(_http.BaseAddress!, $"chat/completions?api-version={ApiVersion}"),
                new Uri(_http.BaseAddress!, "v1/chat/completions"),
            };

            HttpResponseMessage? res = null;
            string? body = null;
            Exception? lastEx = null;

            foreach (var url in tryUrls)
            {
                try
                {
                    System.Diagnostics.Debug.WriteLine($"[AI] POST {url} (model={_model})");
                    using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = content };
                    res = await _http.SendAsync(req);
                    body = await res.Content.ReadAsStringAsync();

                    if (res.StatusCode == System.Net.HttpStatusCode.NotFound)
                    {
                        System.Diagnostics.Debug.WriteLine($"[AI] 404 sur {url} → test route suivante…");
                        continue;
                    }

                    // autre code → on sort de la boucle
                    break;
                }
                catch (Exception ex)
                {
                    lastEx = ex;
                    System.Diagnostics.Debug.WriteLine($"[AI] Exception sur {url}: {ex.Message}");
                }
            }

            if (res is null)
                throw new HttpRequestException("Aucune réponse de l’API.", lastEx);

            if (!res.IsSuccessStatusCode)
                throw new HttpRequestException($"HTTP {(int)res.StatusCode} {res.ReasonPhrase} — {body}");

            using var doc = JsonDocument.Parse(body!);

            // Réponses OpenAI-compatibles: choices[0].message.content
            var root = doc.RootElement;
            var choices = root.GetProperty("choices");
            var msg = choices[0].GetProperty("message");
            var text = msg.GetProperty("content").GetString();
            return text ?? string.Empty;
        }
    }

    // Petit modèle pour représenter les messages de chat
    public sealed class ChatMessage
    {
        public string Role { get; set; } = "user";
        public string Text { get; set; } = string.Empty;

        public static ChatMessage User(string text) => new() { Role = "user", Text = text };
        public static ChatMessage Assistant(string text) => new() { Role = "assistant", Text = text };
        public static ChatMessage System(string text) => new() { Role = "system", Text = text };
    }
}