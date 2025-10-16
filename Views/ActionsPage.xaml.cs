using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel;
using System;
using System.Text.Json;
using System.Threading.Tasks;
using zbeubarium_app.Services;
using zbeubarium_app.Helpers; // ServiceHelper

namespace zbeubarium_app.Views
{
    public partial class ActionsPage : ContentPage
    {
        // Même instance (singleton DI)
        private readonly MqttService _mqtt;

        // Topics alignés
        private const string RelayStateTopic = "pico2w/state/relay";
        private const string CmdTopic = "pico2w/relay/cmd";

        // Commandes
        private const string PumpOnCmd = "on1";
        private const string PumpOffCmd = "off1";
        private const string LightOnCmd = "on2";
        private const string LightOffCmd = "off2";
        private const string AllOnCmd = "on";
        private const string AllOffCmd = "off";

        // Labels XAML
        private Label _waterLabel => this.FindByName<Label>("WaterStateLabel");
        private Label _lightLabel => this.FindByName<Label>("LightStateLabel");
        private Label _allLabel => this.FindByName<Label>("AllStateLabel");

        private bool _pumpIsOn, _lightIsOn, _allIsOn;

        public ActionsPage()
        {
            InitializeComponent();

            _mqtt = ServiceHelper.GetService<MqttService>();

            _mqtt.MessageReceived += OnMqttMessageReceived;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            SetSelected("actions");

            await _mqtt.EnsureConnectedAsync(
                Secrets.MqttHost, Secrets.MqttPort, Secrets.MqttUser, Secrets.MqttPass);

            await _mqtt.SubscribeAsync(RelayStateTopic);

            if (_waterLabel != null) _waterLabel.Text = "OFF";
            if (_lightLabel != null) _lightLabel.Text = "OFF";
            if (_allLabel != null) _allLabel.Text = "OFF";

            await PublishCommandAsync("status"); // ou publie retained côté Pico
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _mqtt.MessageReceived -= OnMqttMessageReceived;
        }

        // --- UI handlers ---
        private async void OnToggleWaterTapped(object? sender, EventArgs e)
        {
            _pumpIsOn = !_pumpIsOn;
            if (_waterLabel != null) _waterLabel.Text = _pumpIsOn ? "ON" : "OFF";
            await PublishCommandAsync(_pumpIsOn ? PumpOnCmd : PumpOffCmd);
        }

        private async void OnToggleLightTapped(object? sender, EventArgs e)
        {
            _lightIsOn = !_lightIsOn;
            if (_lightLabel != null) _lightLabel.Text = _lightIsOn ? "ON" : "OFF";
            await PublishCommandAsync(_lightIsOn ? LightOnCmd : LightOffCmd);
        }

        private async void OnToggleAllTapped(object? sender, EventArgs e)
        {
            _allIsOn = !_allIsOn;
            if (_allLabel != null) _allLabel.Text = _allIsOn ? "ON" : "OFF";
            await PublishCommandAsync(_allIsOn ? AllOnCmd : AllOffCmd);

            _pumpIsOn = _allIsOn;
            _lightIsOn = _allIsOn;
            if (_waterLabel != null) _waterLabel.Text = _pumpIsOn ? "ON" : "OFF";
            if (_lightLabel != null) _lightLabel.Text = _lightIsOn ? "ON" : "OFF";
        }

        private async Task PublishCommandAsync(string command)
        {
            try
            {
                await _mqtt.PublishAsync(CmdTopic, command);
                System.Diagnostics.Debug.WriteLine($"📤 {CmdTopic} <= {command}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MQTT Publish ERROR] {ex.Message}");
            }
        }

        // --- MQTT Rx ---
        private void OnMqttMessageReceived(object? sender, string message)
        {
            System.Diagnostics.Debug.WriteLine($"[ActionsPage] Message MQTT reçu: {message}");
            try
            {
                // format: "[topic] payload"
                var idx = message.IndexOf(']');
                if (idx < 0)
                {
                    System.Diagnostics.Debug.WriteLine("[ActionsPage] Format de message invalide (pas de ']')");
                    return;
                }

                var topic = message.Substring(1, idx - 1);
                var payload = message[(idx + 1)..].Trim();
                
                System.Diagnostics.Debug.WriteLine($"[ActionsPage] Topic: {topic}, Payload: {payload}");

                if (!topic.Equals(RelayStateTopic, StringComparison.OrdinalIgnoreCase))
                {
                    System.Diagnostics.Debug.WriteLine($"[ActionsPage] Topic ignoré (attendu: {RelayStateTopic})");
                    return;
                }

                using var doc = JsonDocument.Parse(payload);
                var root = doc.RootElement;

                bool rel1 = root.TryGetProperty("rel1", out var p1) &&
                            (p1.ValueKind is JsonValueKind.True or JsonValueKind.False) && p1.GetBoolean();
                bool rel2 = root.TryGetProperty("rel2", out var p2) &&
                            (p2.ValueKind is JsonValueKind.True or JsonValueKind.False) && p2.GetBoolean();

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    _pumpIsOn = rel1;
                    _lightIsOn = rel2;
                    _allIsOn = rel1 && rel2;

                    System.Diagnostics.Debug.WriteLine($"[ActionsPage] MAJ UI: rel1={rel1}, rel2={rel2}");
                    System.Diagnostics.Debug.WriteLine($"[ActionsPage] WaterLabel={(_waterLabel != null ? "OK" : "NULL")}, LightLabel={(_lightLabel != null ? "OK" : "NULL")}, AllLabel={(_allLabel != null ? "OK" : "NULL")}");

                    if (_waterLabel != null) _waterLabel.Text = _pumpIsOn ? "ON" : "OFF";
                    if (_lightLabel != null) _lightLabel.Text = _lightIsOn ? "ON" : "OFF";
                    if (_allLabel != null) _allLabel.Text = _allIsOn ? "ON" : "OFF";
                    
                    System.Diagnostics.Debug.WriteLine($"[ActionsPage] ✅ UI mise à jour");
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MQTT Parse ERROR] {ex.Message}");
            }
        }

        // --- Bottom nav ---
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