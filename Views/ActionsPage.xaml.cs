using Microsoft.Maui.Controls;
using System;
using System.Text.Json;
using System.Threading.Tasks;
using zbeubarium_app.Services;

namespace zbeubarium_app.Views
{
    public partial class ActionsPage : ContentPage
    {
        private readonly MqttService _mqtt;

        // Topics (état et commandes)
        private const string RelayStateTopic = "pico2w/state/relay"; // état {"rel1":bool,"rel2":bool}
        private const string CmdTopic = "pico2w/relay/cmd";    // <-- TOPIC DE COMMANDES

        // Commandes
        private const string PumpOnCmd = "on1";   // relai 1
        private const string PumpOffCmd = "off1";
        private const string LightOnCmd = "on2";   // relai 2
        private const string LightOffCmd = "off2";
        private const string AllOnCmd = "on";    // global
        private const string AllOffCmd = "off";

        // Accès XAML par nom
        private Label _waterLabel => this.FindByName<Label>("WaterStateLabel");
        private Label _lightLabel => this.FindByName<Label>("LightStateLabel");
        private Label _allLabel => this.FindByName<Label>("AllStateLabel");

        // États locaux (seront synchronisés par le topic d’état)
        private bool _pumpIsOn = false;
        private bool _lightIsOn = false;
        private bool _allIsOn = false;

        public ActionsPage(MqttService mqtt)
        {
            InitializeComponent();
            _mqtt = mqtt;
            _mqtt.MessageReceived += OnMqttMessageReceived;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            SetSelected("actions");

            await EnsureMqttAsync();
            await _mqtt.SubscribeAsync(RelayStateTopic);

            // valeurs initiales
            if (_waterLabel != null) _waterLabel.Text = "OFF";
            if (_lightLabel != null) _lightLabel.Text = "OFF";
            if (_allLabel != null) _allLabel.Text = "OFF";

            await PublishCommandAsync("status"); // demande l’état retained
        }

        private async Task EnsureMqttAsync()
        {
            if (_mqtt.IsConnected) return;
            await _mqtt.ConnectAsync("20.199.83.120", 1883, "terrarium", "samy");
        }

        // ---------- Tap handlers ----------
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

            // reflète visuellement
            _pumpIsOn = _allIsOn;
            _lightIsOn = _allIsOn;
            if (_waterLabel != null) _waterLabel.Text = _pumpIsOn ? "ON" : "OFF";
            if (_lightLabel != null) _lightLabel.Text = _lightIsOn ? "ON" : "OFF";
        }

        private async Task PublishCommandAsync(string command)
        {
            try
            {
                await _mqtt.PublishAsync(CmdTopic, command); // publie sur pico2w/relai/cmd
                Console.WriteLine($"📤 {CmdTopic} <= {command}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MQTT Publish ERROR] {ex.Message}");
            }
        }

        // ---------- MQTT Rx ----------
        private void OnMqttMessageReceived(object? sender, string message)
        {
            try
            {
                var idx = message.IndexOf(']');
                if (idx < 0) return;

                var topic = message.Substring(1, idx - 1);
                var payload = message[(idx + 1)..].Trim();

                if (topic != RelayStateTopic) return;

                using var doc = JsonDocument.Parse(payload);
                var root = doc.RootElement;

                bool rel1 = root.TryGetProperty("rel1", out var r1) && r1.ValueKind == JsonValueKind.True;
                bool rel2 = root.TryGetProperty("rel2", out var r2) && r2.ValueKind == JsonValueKind.True;

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    _pumpIsOn = rel1;
                    _lightIsOn = rel2;
                    _allIsOn = rel1 && rel2;

                    if (_waterLabel != null) _waterLabel.Text = _pumpIsOn ? "ON" : "OFF";
                    if (_lightLabel != null) _lightLabel.Text = _lightIsOn ? "ON" : "OFF";
                    if (_allLabel != null) _allLabel.Text = _allIsOn ? "ON" : "OFF";
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MQTT Parse ERROR] {ex.Message}");
            }
        }

        // ---------- Bottom nav ----------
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