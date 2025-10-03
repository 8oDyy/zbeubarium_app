using System.Text.Json.Serialization;

namespace zbeubarium_app.Models
{
    public sealed class GenericSensorDto
    {
        [JsonPropertyName("ts")] public long? Ts { get; set; }
        [JsonPropertyName("ok")] public bool? Ok { get; set; }
        [JsonPropertyName("error")] public string? Error { get; set; }
        [JsonPropertyName("unit")] public string? Unit { get; set; }

        // valeurs possibles selon capteur
        [JsonPropertyName("percent")] public double? Percent { get; set; }
        [JsonPropertyName("value")] public double? Value { get; set; }
        [JsonPropertyName("hum")] public double? Humidity { get; set; }
        [JsonPropertyName("temp")] public double? Temperature { get; set; }
        [JsonPropertyName("lux")] public double? Lux { get; set; }
        [JsonPropertyName("moisture")] public double? Moisture { get; set; }
    }
}