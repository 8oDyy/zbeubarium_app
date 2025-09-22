using Microsoft.Maui.Controls;

namespace zbeubarium_app.Views
{
    public partial class AccueilPage : ContentPage
    {
        public AccueilPage()
        {
            InitializeComponent();
        }

        private async void GoActions(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//actions");
        }

        private async void GoCulture(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//culture");
        }

        private async void GoInfo(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//info");
        }
    }
}