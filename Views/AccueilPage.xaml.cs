using Microsoft.Maui.Controls;
using zbeubarium_app.Controllers;
using zbeubarium_app.Models;

namespace zbeubarium_app.Views
{
    public partial class AccueilPage : ContentPage
    {
        private readonly SensorController _controller = new();

        public AccueilPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            // Appel API pour récupérer les données capteurs
            var reading = await _controller.GetLatestAsync();
            if (reading != null)
            {
                // ⚡️ Mets à jour ton UI (Label/TextBlock définis dans ton XAML)
                // Exemple : suppose que tu as des Labels avec x:Name="LblTemp", "LblHum", etc.
                LblTemp.Text = $"{reading.Temperature:0.0} °C";
                LblHum.Text = $"{reading.Humidity:0}%";
                LblLight.Text = $"{reading.Light:0}";
                LblPump.Text = reading.PumpOn ? "ON" : "OFF";
                LblFan.Text = reading.FanOn ? "ON" : "OFF";
            }
            else
            {
                await DisplayAlert("Erreur", "Impossible de récupérer les capteurs via l’API.", "OK");
            }
        }

        // Navigation
        private async void GoActions(object sender, EventArgs e)
            => await Shell.Current.GoToAsync("//actions");

        private async void GoCulture(object sender, EventArgs e)
            => await Shell.Current.GoToAsync("//culture");

        private async void GoInfo(object sender, EventArgs e)
            => await Shell.Current.GoToAsync("//info");
    }
}
