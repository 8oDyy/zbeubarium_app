using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace zbeubarium_app.Models
{
    // --- Réponses LISTE ---
    public sealed class SpeciesListResponse
    {
        public List<SpeciesListItem> Data { get; set; } = new();
        public int? To { get; set; }
        public int? Per_Page { get; set; }
        public int? Current_Page { get; set; }
        public int? From { get; set; }
        public int? Last_Page { get; set; }
        public int? Total { get; set; }
    }

    public sealed class SpeciesListItem
    {
        public int Id { get; set; }
        public string? Common_Name { get; set; }
        public List<string>? Scientific_Name { get; set; }
        public DefaultImage? Default_Image { get; set; }

        // Helper d’affichage
        [JsonIgnore]
        public string DisplayName => !string.IsNullOrWhiteSpace(Common_Name)
            ? Common_Name!
            : (Scientific_Name is { Count: > 0 } ? string.Join(", ", Scientific_Name!) : $"#{Id}");
    }

    public sealed class DefaultImage
    {
        public string? Small_Url { get; set; }
        public string? Thumbnail { get; set; }
        public string? Medium_Url { get; set; }
        public string? Regular_Url { get; set; }
        public string? Original_Url { get; set; }
    }

    // --- Réponse DETAILS ---
    public sealed class SpeciesDetails
    {
        public int Id { get; set; }
        public string? Common_Name { get; set; }
        public List<string>? Scientific_Name { get; set; }
        public string? Family { get; set; }
        public string? Type { get; set; }
        public string? Cycle { get; set; }
        public string? Watering { get; set; }
        public List<string>? Sunlight { get; set; }
        public DefaultImage? Default_Image { get; set; }

        // ⬇️ IMPORTANT : dimensions devient FlexibleDimensions (tolérant string/obj/array/null)
        [JsonPropertyName("dimensions")]
        public FlexibleDimensions? Dimensions { get; set; }

        public WateringBenchmark? Watering_General_Benchmark { get; set; }
    }

    // ⚠️ L’ancienne classe Dimensions a été SUPPRIMÉE.
    // On utilise désormais FlexibleDimensions (défini dans Models/FlexibleDimensions.cs).

    public sealed class WateringBenchmark
    {
        public string? Unit { get; set; }
        public string? Value { get; set; } // ex: "5-7"
    }
}
