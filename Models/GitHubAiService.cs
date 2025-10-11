using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using zbeubarium_app.Models;

namespace zbeubarium_app.Services;

public sealed class GitHubAiService
{
    private static readonly Uri BaseUri = new("https://models.inference.ai.azure.com");
    private const string ChatCompletionsPath = "/chat/completions";
    private const string DefaultModel = "Phi-3.5-mini-instruct";

    private readonly HttpClient _http;

    public GitHubAiService(HttpClient? httpClient = null)
    {
        _http = httpClient ?? new HttpClient { BaseAddress = BaseUri };
    }

    public async Task<string> ChatAsync(
        string userPrompt,
        IEnumerable<ChatMessage>? history = null,
        string? model = null,
        CancellationToken ct = default)
    {
        var token = Environment.GetEnvironmentVariable("GITHUB_TOKEN");
        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("Variable d’environnement GITHUB_TOKEN absente.");

        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        _http.DefaultRequestHeaders.Accept.Clear();
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        // Historique minimal + message courant
        var messages = new List<object>
        {
            new { role = "system", content = "Tu es un assistant jardinage pour un terrarium connecté (Zbeubarium). Réponds en français, clair et concis. Si on te donne des mesures (humidité, lux, température), adapte tes conseils." }
        };

        if (history != null)
        {
            foreach (var m in history)
                messages.Add(new { role = m.Role, content = m.Text });
        }

        messages.Add(new { role = "user", content = userPrompt });

        var payload = new
        {
            model = model ?? DefaultModel,
            messages,
            temperature = 0.7,
            max_tokens = 400
        };

        var json = JsonSerializer.Serialize(payload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var resp = await _http.PostAsync(ChatCompletionsPath, content, ct);
        resp.EnsureSuccessStatusCode();

        using var body = await resp.Content.ReadAsStreamAsync(ct);

        // Réponse OpenAI-compatible: { choices: [ { message: { role, content } } ] }
        using var doc = await JsonDocument.ParseAsync(body, cancellationToken: ct);
        var root = doc.RootElement;

        var choices = root.GetProperty("choices");
        if (choices.GetArrayLength() == 0) return "…";

        var message = choices[0].GetProperty("message");
        var contentText = message.GetProperty("content").GetString();
        return contentText ?? "…";
    }
}