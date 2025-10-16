using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace zbeubarium_app.Models
{
    [JsonConverter(typeof(FlexibleDimensionsConverter))]
    public sealed class FlexibleDimensions
    {
        public string? AsText { get; set; }
        public double? HeightCm { get; set; }
        public double? WidthCm { get; set; }

        public override string ToString()
        {
            if (!string.IsNullOrWhiteSpace(AsText)) return AsText!;
            var h = HeightCm is null ? "" : $"{HeightCm:0.#} cm";
            var w = WidthCm is null ? "" : $"{WidthCm:0.#} cm";
            var both = string.Join(" × ", new[] { h, w }.Where(s => !string.IsNullOrWhiteSpace(s)));
            return string.IsNullOrWhiteSpace(both) ? "—" : both;
        }
    }

    public sealed class FlexibleDimensionsConverter : JsonConverter<FlexibleDimensions?>
    {
        public override FlexibleDimensions? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null) return null;

            // "dimensions": "50–80 cm"
            if (reader.TokenType == JsonTokenType.String)
                return new FlexibleDimensions { AsText = reader.GetString() };

            // "dimensions": { "height_cm": 80, "width_cm": 40, "text": "50–80 cm" }
            if (reader.TokenType == JsonTokenType.StartObject)
            {
                using var doc = JsonDocument.ParseValue(ref reader);
                var root = doc.RootElement;

                double? height = TryGetDouble(root, "height_cm") ?? TryGetDouble(root, "height");
                double? width = TryGetDouble(root, "width_cm") ?? TryGetDouble(root, "width");
                string? text = root.TryGetProperty("text", out var t) ? t.GetString() : null;

                return new FlexibleDimensions { HeightCm = height, WidthCm = width, AsText = text };
            }

            // "dimensions": [ ... ]  -> on concatène
            if (reader.TokenType == JsonTokenType.StartArray)
            {
                using var doc = JsonDocument.ParseValue(ref reader);
                var s = string.Join(" / ", doc.RootElement.EnumerateArray().Select(e => e.ToString()));
                return new FlexibleDimensions { AsText = s };
            }

            // fallback: on capture la valeur brute en texte
            using (var doc2 = JsonDocument.ParseValue(ref reader))
            {
                return new FlexibleDimensions { AsText = doc2.RootElement.GetRawText() };
            }
        }

        public override void Write(Utf8JsonWriter writer, FlexibleDimensions? value, JsonSerializerOptions options)
        {
            if (value is null) { writer.WriteNullValue(); return; }

            if (value.AsText is not null && value.HeightCm is null && value.WidthCm is null)
            { writer.WriteStringValue(value.AsText); return; }

            writer.WriteStartObject();
            if (value.AsText is not null) writer.WriteString("text", value.AsText);
            if (value.HeightCm is not null) writer.WriteNumber("height_cm", value.HeightCm.Value);
            if (value.WidthCm is not null) writer.WriteNumber("width_cm", value.WidthCm.Value);
            writer.WriteEndObject();
        }

        private static double? TryGetDouble(JsonElement el, string name)
            => el.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Number ? p.GetDouble() : (double?)null;
    }
}
