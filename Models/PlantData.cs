using System.Text.Json.Serialization;

namespace zbeubarium_app.Models
{
    public class PlantData
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("latin")]
        public string Latin { get; set; } = string.Empty;

        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("imageUrl")]
        public string ImageUrl { get; set; } = string.Empty;

        [JsonPropertyName("days_to_maturity")]
        public int DaysToMaturity { get; set; }

        [JsonPropertyName("sow_window")]
        public SowWindow? SowWindow { get; set; }

        [JsonPropertyName("notes")]
        public string Notes { get; set; } = string.Empty;
    }

    public class SowWindow
    {
        [JsonPropertyName("startMonth")]
        public int StartMonth { get; set; }

        [JsonPropertyName("endMonth")]
        public int EndMonth { get; set; }
    }
}
