using System;
using Microsoft.Maui.Controls;

namespace zbeubarium_app.Views
{
    public partial class ActionsPage : ContentPage
    {
        private bool _waterOn;
        private bool _fanOn;
        private int _lumLevel;

        // Références récupérées dynamiquement depuis le XAML
        private Button _waterBtn;
        private Button _fanBtn;

        public ActionsPage()
        {
            InitializeComponent();

            // Récupération des boutons par leur x:Name défini dans le XAML
            _waterBtn = this.FindByName<Button>("WaterToggleBtn");
            _fanBtn = this.FindByName<Button>("FanToggleBtn");

            UpdateTogglesUi();
        }

        void OnArrosageToggleClicked(object sender, EventArgs e)
        {
            _waterOn = !_waterOn;
            // TODO: publier MQTT / appeler API si besoin
            UpdateTogglesUi();
        }

        void OnVentilationToggleClicked(object sender, EventArgs e)
        {
            _fanOn = !_fanOn;
            // TODO: publier MQTT / appeler API si besoin
            UpdateTogglesUi();
        }

        async void OnLuminositePlusClicked(object sender, EventArgs e)
        {
            _lumLevel++;
            // TODO: envoyer commande “luminosité +”
            await DisplayAlert("Info", $"Luminosité : {_lumLevel}", "OK");
        }

        async void OnLuminositeMoinsClicked(object sender, EventArgs e)
        {
            _lumLevel--;
            // TODO: envoyer commande “luminosité -”
            await DisplayAlert("Info", $"Luminosité : {_lumLevel}", "OK");
        }

        void UpdateTogglesUi()
        {
            if (_waterBtn != null) _waterBtn.Text = _waterOn ? "ON" : "OFF";
            if (_fanBtn != null) _fanBtn.Text = _fanOn ? "ON" : "OFF";
        }

        // Navigation — nécessite les routes dans AppShell (AccueilPage / CulturePage)
        async void OnGoAccueil(object sender, EventArgs e)
            => await Shell.Current.GoToAsync("//AccueilPage");

        async void OnGoCulture(object sender, EventArgs e)
            => await Shell.Current.GoToAsync("//CulturePage");
    }
}