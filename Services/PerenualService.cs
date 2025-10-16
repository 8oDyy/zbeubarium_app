using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using zbeubarium_app.Models;

namespace zbeubarium_app.Services;

public sealed class PerenualApiService
{
    private readonly HttpClient _http;
    private readonly string _apiKey;

    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNameCaseInsensitive = true
    };

    // caches simples en mémoire pour limiter les appels (Free tier ~100 req/jour)
    private readonly Dictionary<string, SpeciesListResponse> _listCache = new();
    private readonly Dictionary<int, SpeciesDetails> _detailsCache = new();

    public PerenualApiService(HttpClient http, string? apiKey = null)
    {
        _http = http;
        _http.BaseAddress ??= new Uri("https://perenual.com/");
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        _apiKey = apiKey
                  ?? Secret.PerenualKey
                  ?? Environment.GetEnvironmentVariable("PERENUAL_KEY")
                  ?? throw new InvalidOperationException("Clé Perenual manquante. Vérifiez Secret.PerenualKey ou PERENUAL_KEY.");
    }

    public async Task<SpeciesListResponse> GetSpeciesListAsync(string? query = null, int page = 1, string? order = null)
    {
        string key = $"q={query ?? ""}&page={page}" + (string.IsNullOrWhiteSpace(order) ? "" : $"&order={order}");
        if (_listCache.TryGetValue(key, out var cached)) return cached;

        var url = $"api/v2/species-list?key={_apiKey}&page={page}";
        if (!string.IsNullOrWhiteSpace(query)) url += $"&q={Uri.EscapeDataString(query)}";
        // ⚠️ ne PAS ajouter &order par défaut : certains clusters renvoient 500
        if (!string.IsNullOrWhiteSpace(order)) url += $"&order={order}";

        using var resp = await _http.GetAsync(url);
        await EnsureOk(resp, "Erreur lors du chargement de la liste des plantes");

        var data = await resp.Content.ReadAsStringAsync();
        var parsed = JsonSerializer.Deserialize<SpeciesListResponse>(data, _json) ?? new SpeciesListResponse();
        _listCache[key] = parsed;
        return parsed;
    }


    public async Task<SpeciesDetails?> GetSpeciesDetailsAsync(int id)
    {
        if (_detailsCache.TryGetValue(id, out var cached))
            return cached;

        var url = $"api/v2/species/details/{id}?key={_apiKey}";
        using var resp = await _http.GetAsync(url);
        await EnsureOk(resp, $"Erreur lors du chargement des détails (id={id})");

        var data = await resp.Content.ReadAsStringAsync();
        var parsed = JsonSerializer.Deserialize<SpeciesDetails>(data, _json);
        if (parsed is not null) _detailsCache[id] = parsed;
        return parsed;
    }

    private static async Task EnsureOk(HttpResponseMessage resp, string prefix)
    {
        if (resp.IsSuccessStatusCode) return;

        var body = await resp.Content.ReadAsStringAsync();

        if (resp.StatusCode == HttpStatusCode.TooManyRequests || (int)resp.StatusCode == 429)
            throw new HttpRequestException($"{prefix} : quota/jour atteint (429). Détails: {body}");

        throw new HttpRequestException($"{prefix} : {(int)resp.StatusCode} {resp.ReasonPhrase}. Détails: {body}");
    }
}
