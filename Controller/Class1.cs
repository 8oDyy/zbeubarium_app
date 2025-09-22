using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using zbeubarium_app.Models;

namespace zbeubarium_app.Controllers;

public class SensorController
{
    private readonly HttpClient _http;

    public SensorController()
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri("https://TON-DOMAINE/") // ton API
        };
    }

    public async Task<SensorReading?> GetLatestAsync(CancellationToken ct = default)
    {
        try
        {
            return await _http.GetFromJsonAsync<SensorReading>("api/sensors/latest", ct);
        }
        catch
        {
            return null; // tu peux logger l'erreur si besoin
        }
    }

    public async Task<bool> TogglePumpAsync(CancellationToken ct = default)
    {
        var response = await _http.PostAsync("api/actuators/pump/toggle", null, ct);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> ToggleFanAsync(CancellationToken ct = default)
    {
        var response = await _http.PostAsync("api/actuators/fan/toggle", null, ct);
        return response.IsSuccessStatusCode;
    }
}