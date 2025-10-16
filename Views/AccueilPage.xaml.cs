using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel; // MainThread
using System;
using System.Globalization;
using zbeubarium_app.Services;
using zbeubarium_app.Helpers; // ServiceHelper

namespace zbeubarium_app.Views
{
    public partial class AccueilPage : ContentPage
    {
        // Même instance (DI) pour toute l'app
        private readonly MqttService _mqtt;
        private readonly GitHubAiService _ai;

        private EventHandler<string>? _statusHandler;
        private bool _isSubscribed;

        private static readonly CultureInfo Ui = CultureInfo.GetCultureInfo("fr-FR");

        public AccueilPage()
        {
            InitializeComponent();

            System.Diagnostics.Debug.WriteLine("[AccueilPage] 🏗️ Constructeur appelé");

            // ⚠️ Ne plus utiliser DependencyService ici
            _mqtt = ServiceHelper.GetService<MqttService>();
            _ai = ServiceHelper.GetService<GitHubAiService>();

            _mqtt.MessageReceived += OnMqttMessageReceived;
            _statusHandler = OnMqttStatusChanged;
            _mqtt.StatusChanged += _statusHandler;
            
            System.Diagnostics.Debug.WriteLine("[AccueilPage] ✅ Handlers MQTT enregistrés");
        }

        private void OnMqttStatusChanged(object? sender, string msg)
            => System.Diagnostics.Debug.WriteLine($"[MQTT Status] {msg}");

        private void OnMqttMessageReceived(object? sender, string message)
        {
            // Ex: [pico2w/state/soil] {...}
            System.Diagnostics.Debug.WriteLine($"[AccueilPage] ✅ MESSAGE REÇU: {message}");
            
            try
            {
                // Parser le format "[topic] payload"
                var idx = message.IndexOf(']');
                if (idx < 0) return;

                var topic = message.Substring(1, idx - 1);
                var payload = message[(idx + 1)..].Trim();

                System.Diagnostics.Debug.WriteLine($"[AccueilPage] Topic: {topic}, Payload: {payload}");

                // Traiter selon le topic
                if (topic == "pico2w/state/dht11")
                {
                    UpdateDht11Data(payload);
                }
                else if (topic == "pico2w/state/soil")
                {
                    UpdateSoilData(payload);
                }                else if (topic == "pico2w/state/ldr" || topic == "pico2w/state/light")
                {
                    UpdateLightData(payload);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AccueilPage] Erreur parsing: {ex.Message}");
            }
        }

        private void UpdateDht11Data(string json)
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (root.TryGetProperty("ok", out var okProp) && okProp.GetBoolean())
                {
                    var temp = root.TryGetProperty("temp", out var t) ? t.GetDouble() : 0;
                    var hum = root.TryGetProperty("hum", out var h) ? h.GetDouble() : 0;

                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        TemperatureValue.Text = $"{temp:F1}°C";
                        AirHumidityValue.Text = $"{hum:F0}%";
                        System.Diagnostics.Debug.WriteLine($"[AccueilPage] UI MAJ: Temp={temp}°C, Hum={hum}%");
                    });
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[AccueilPage] DHT11: ok=false ou absent");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AccueilPage] Erreur DHT11: {ex.Message}");
            }
        }

        private void UpdateSoilData(string json)
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                var root = doc.RootElement;

                // Le capteur envoie "percent" pas "humidity"
                if (root.TryGetProperty("percent", out var percentProp))
                {
                    var percent = percentProp.GetDouble();
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        SoilHumidityValue.Text = $"{percent:F0}%";
                        System.Diagnostics.Debug.WriteLine($"[AccueilPage] UI MAJ: Sol={percent:F0}%");
                    });
                }
                else if (root.TryGetProperty("humidity", out var humProp))
                {
                    var hum = humProp.GetInt32();
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        SoilHumidityValue.Text = $"{hum}%";
                        System.Diagnostics.Debug.WriteLine($"[AccueilPage] UI MAJ: Sol={hum}%");
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AccueilPage] Erreur Soil: {ex.Message}");
            }
        }

        private void UpdateLightData(string json)
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (root.TryGetProperty("ok", out var okProp) && okProp.GetBoolean())
                {
                    if (root.TryGetProperty("lux", out var luxProp))
                    {
                        var lux = luxProp.GetDouble();
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            LightValue.Text = $"{lux:F0} lux";
                            System.Diagnostics.Debug.WriteLine($"[AccueilPage] UI MAJ: Light={lux:F0} lux");
                        });
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[AccueilPage] LDR: ok=false ou absent");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AccueilPage] Erreur Light: {ex.Message}");
            }
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            SetSelected("accueil");
            
            // Réenregistrer les handlers au cas où ils auraient été supprimés
            _mqtt.MessageReceived -= OnMqttMessageReceived; // Éviter les doublons
            _mqtt.MessageReceived += OnMqttMessageReceived;
            System.Diagnostics.Debug.WriteLine("[AccueilPage] 🔄 Handler MessageReceived réenregistré");

            // Toujours les mêmes paramètres (un seul broker)
            await _mqtt.EnsureConnectedAsync(
                Secrets.MqttHost, Secrets.MqttPort, Secrets.MqttUser, Secrets.MqttPass);

            if (!_isSubscribed)
            {
                _isSubscribed = true;

                await _mqtt.SubscribeAsync("pico2w/state/soil");
                await _mqtt.SubscribeAsync("pico2w/state/dht11");
                await _mqtt.SubscribeAsync("pico2w/state/ldr");
                await _mqtt.SubscribeAsync("pico2w/state/relay");

                // Débug puissant : décommente 10s pour tout voir passer
                // await _mqtt.SubscribeAsync("#");
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _mqtt.MessageReceived -= OnMqttMessageReceived;
            if (_statusHandler is not null) _mqtt.StatusChanged -= _statusHandler;
        }

        private async void OnOpenChatModal(object? sender, EventArgs e)
        {
            await Navigation.PushModalAsync(new NavigationPage(new ChatPage(_ai)));
        }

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