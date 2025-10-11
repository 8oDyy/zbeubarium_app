using Microsoft.Maui.Controls;
using System;
using System.Globalization;
using System.Text.Json;
using zbeubarium_app.Services;
using zbeubarium_app.Views;

namespace zbeubarium_app.Views
{
    public partial class AccueilPage : ContentPage
    {
        private readonly MqttService _mqtt;

        public AccueilPage(MqttService mqtt)
        {
            InitializeComponent();
            _mqtt = mqtt;

            _mqtt.MessageReceived += OnMqttMessageReceived;
            _mqtt.StatusChanged += (s, msg) =>
            {
                Console.WriteLine($"[MQTT Status] {msg}");
            };
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            SetSelected("accueil");

            if (!_mqtt.IsConnected)
            {
                await _mqtt.ConnectAsync("20.199.83.120", 1883, "terrarium", "samy");

                await _mqtt.SubscribeAsync("pico2w/state/soil");
                await _mqtt.SubscribeAsync("pico2w/state/dht11");
                await _mqtt.SubscribeAsync("pico2w/state/light");   // ✅ topic luminosité
                await _mqtt.SubscribeAsync("pico2w/state/relais");  // optionnel
            }
        }

        // -------- Helpers parsing --------
        private static bool TryParseLooseNumber(string s, out double v)
        {
            var cleaned = (s ?? string.Empty).Replace("%", "").Trim();
            return double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }

        private sealed record Dht11Dto(bool? ok, double? temp, double? hum);

        private static Dht11Dto ParseDht11(string payload)
        {
            try
            {
                using var doc = JsonDocument.Parse(payload);
                var root = doc.RootElement;

                bool? ok = root.TryGetProperty("ok", out var okEl) && okEl.ValueKind == JsonValueKind.False ? false : (bool?)true;
                double? temp = root.TryGetProperty("temp", out var tEl) && tEl.TryGetDouble(out var t) ? t : null;
                double? hum = root.TryGetProperty("hum", out var hEl) && hEl.TryGetDouble(out var h) ? h : null;

                return new Dht11Dto(ok, temp, hum);
            }
            catch
            {
                // fallback si pas JSON : essayer nombre brut pour l’humidité
                if (TryParseLooseNumber(payload, out var n))
                    return new Dht11Dto(true, null, n);
                return new Dht11Dto(null, null, null);
            }
        }

        private static (bool ok, double? percent) ParseSoil(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                bool ok = !root.TryGetProperty("ok", out var okEl) || okEl.ValueKind != JsonValueKind.False;
                double? percent = root.TryGetProperty("percent", out var pEl) && pEl.TryGetDouble(out var p) ? p : null;
                return (ok, percent);
            }
            catch
            {
                return (false, null);
            }
        }

        private static (bool ok, double? lux) ParseLight(string payload)
        {
            // Accepte JSON { lux: 1.20 } ou simple nombre "1.2"
            if (TryParseLooseNumber(payload, out var n))
                return (true, n);

            try
            {
                using var doc = JsonDocument.Parse(payload);
                var root = doc.RootElement;

                bool ok = !root.TryGetProperty("ok", out var okEl) || okEl.ValueKind != JsonValueKind.False;
                double? lux = root.TryGetProperty("lux", out var lEl) && lEl.TryGetDouble(out var l) ? l : null;

                // fallback si certaines versions envoient "value"
                if (lux is null && root.TryGetProperty("value", out var vEl) && vEl.TryGetDouble(out var v)) lux = v;

                return (ok, lux);
            }
            catch
            {
                return (false, null);
            }
        }

        private void OnMqttMessageReceived(object? sender, string message)
        {
            try
            {
                // message = "[topic] payload"
                var splitIndex = message.IndexOf(']');
                if (splitIndex == -1) return;

                var topic = message.Substring(1, splitIndex - 1);
                var payload = message[(splitIndex + 1)..].Trim();

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    switch (topic)
                    {
                        // -------- humidité du sol --------
                        case "pico2w/state/soil":
                            {
                                var (ok, percent) = ParseSoil(payload);
                                SoilHumidityValue.Text = ok && percent.HasValue
                                    ? $"{percent.Value.ToString("F2", CultureInfo.InvariantCulture)}%"
                                    : "—%";
                                break;
                            }

                        // -------- DHT11 : hum + temp --------
                        case "pico2w/state/dht11":
                            {
                                var dto = ParseDht11(payload);

                                // humidité de l’air
                                AirHumidityValue.Text = (dto.ok != false && dto.hum.HasValue)
                                    ? $"{dto.hum.Value.ToString("F2", CultureInfo.InvariantCulture)}%"
                                    : "—%";

                                // température de l’air
                                if (dto.ok != false && dto.temp.HasValue)
                                    TemperatureValue.Text = $"{dto.temp.Value.ToString("F2", CultureInfo.InvariantCulture)}°C";
                                else if (string.IsNullOrEmpty(TemperatureValue.Text) || TemperatureValue.Text == "—°C")
                                    TemperatureValue.Text = "—°C";
                                break;
                            }

                        // -------- luminosité --------
                        case "pico2w/state/light":
                            {
                                var (ok, lux) = ParseLight(payload);
                                LightValue.Text = ok && lux.HasValue
                                    ? $"{lux.Value.ToString("F2", CultureInfo.InvariantCulture)} lux"
                                    : "— lux";
                                break;
                            }

                        // -------- relais (à afficher dans une tuile dédiée si besoin) --------
                        case "pico2w/state/relais":
                            {
                                // rien ici pour ne pas écraser la température
                                break;
                            }
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Erreur parsing MQTT: {ex.Message}");
            }
        }

        // -------- Toolbar : ouvrir la page de chat modale --------
        private async void OnOpenChatModal(object? sender, EventArgs e)
        {
            // Instancie le service IA simplement (clé via env GITHUB_TOKEN)
            var aiService = new GitHubAiService();
            var page = new ChatPage(aiService);
            await Navigation.PushModalAsync(new NavigationPage(page));
        }

        // -------- Navigation bottom bar --------
        async void OnNavTapped(object? sender, TappedEventArgs e)
        {
            if (e?.Parameter is not string route) return;
            SetSelected(route);
            await Shell.Current.GoToAsync($"//{route}");
        }

        void SetSelected(string route)
        {
            TabActions.BackgroundColor = Colors.Transparent;
            TabAccueil.BackgroundColor = Colors.Transparent;
            TabCulture.BackgroundColor = Colors.Transparent;

            var selected = Color.FromArgb("#D9D3BC");
            switch (route)
            {
                case "actions": TabActions.BackgroundColor = selected; break;
                case "culture": TabCulture.BackgroundColor = selected; break;
                default: TabAccueil.BackgroundColor = selected; break;
            }
        }
    }
}