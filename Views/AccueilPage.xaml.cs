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

            // ⚠️ Ne plus utiliser DependencyService ici
            _mqtt = ServiceHelper.GetService<MqttService>();
            _ai = ServiceHelper.GetService<GitHubAiService>();

            _mqtt.MessageReceived += OnMqttMessageReceived;
            _statusHandler = OnMqttStatusChanged;
            _mqtt.StatusChanged += _statusHandler;
        }

        private void OnMqttStatusChanged(object? sender, string msg)
            => System.Diagnostics.Debug.WriteLine($"[MQTT Status] {msg}");

        private void OnMqttMessageReceived(object? sender, string message)
        {
            // Ex: [pico2w/state/soil] {...}
            System.Diagnostics.Debug.WriteLine($"[MQTT] {message}");
            // MainThread.BeginInvokeOnMainThread(() => { /* MAJ UI plus tard */ });
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            SetSelected("accueil");

            // Toujours les mêmes paramètres (un seul broker)
            await _mqtt.EnsureConnectedAsync(
                Secrets.MqttHost, Secrets.MqttPort, Secrets.MqttUser, Secrets.MqttPass);

            if (!_isSubscribed)
            {
                _isSubscribed = true;

                await _mqtt.SubscribeAsync("pico2w/state/soil");
                await _mqtt.SubscribeAsync("pico2w/state/dht11");
                await _mqtt.SubscribeAsync("pico2w/state/light");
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