using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel; // MainThread
using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using MQTTnet;                          // OK même si non utilisé (warning possible)
using zbeubarium_app.Services;

namespace zbeubarium_app.Views
{
    public partial class AccueilPage : ContentPage
    {
        private readonly MqttService _mqtt;
        private readonly GitHubAiService _ai;

        private EventHandler<string>? _statusHandler;
        private bool _isSubscribed;

        private static readonly CultureInfo Ui = CultureInfo.GetCultureInfo("fr-FR");

        public AccueilPage() : this(
            DependencyService.Get<MqttService>() ?? new MqttService(),
            DependencyService.Get<GitHubAiService>() ?? new GitHubAiService(new HttpClient()))

        { 
        }

        public AccueilPage(MqttService mqtt, GitHubAiService ai)
        {
            InitializeComponent();
            _mqtt = mqtt;
            _ai = ai;

            _mqtt.MessageReceived += OnMqttMessageReceived;
            _statusHandler = OnMqttStatusChanged;
            _mqtt.StatusChanged += _statusHandler;
        }

        private void OnMqttStatusChanged(object? sender, string msg)
            => Console.WriteLine($"[MQTT Status] {msg}");

        private void OnMqttMessageReceived(object? sender, string message)
        {
            // Exemple : log léger pour vérifier que ça arrive bien
            System.Diagnostics.Debug.WriteLine($"[MQTT] {message}");

            // (optionnel) si tu veux mettre à jour l’UI plus tard, fais-le via MainThread ici.
            // MainThread.BeginInvokeOnMainThread(() => { /* maj labels */ });
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            SetSelected("accueil");

            if (!_mqtt.IsConnected)
            {
                await _mqtt.ConnectAsync("20.199.83.120", 1883, "terrarium", "samy");
            }

            if (!_isSubscribed)
            {
                _isSubscribed = true;
                await _mqtt.SubscribeAsync("pico2w/state/soil");
                await _mqtt.SubscribeAsync("pico2w/state/dht11");
                await _mqtt.SubscribeAsync("pico2w/state/light");
                await _mqtt.SubscribeAsync("pico2w/state/relais");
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