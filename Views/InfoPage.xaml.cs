using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel; // MainThread
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using zbeubarium_app.Services;

namespace zbeubarium_app.Views
{
    public partial class InfoPage : ContentPage
    {
        private readonly int _id;
        private readonly PerenualApiService _perenualService;
        private bool _loaded;
        private CancellationTokenSource? _cts;

        public InfoPage(int id, PerenualApiService? perenualService = null)
        {
            InitializeComponent();
            _id = id;
            Title = "Informations plante";
            
            // Utiliser DI ou fallback pour compatibilité
            _perenualService = perenualService ?? new PerenualApiService(
                new HttpClient { BaseAddress = new Uri("https://perenual.com/") },
                Secret.PerenualKey);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (_loaded) return;
            _ = LoadAsync();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _cts?.Cancel();
        }

        private async void OnBackClicked(object? sender, EventArgs e)
        {
            await Navigation.PopAsync();
        }

        private static string F(string? value, string fallback) =>
            string.IsNullOrWhiteSpace(value) ? fallback : value!;

        private async Task LoadAsync()
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;

            try
            {
                MainThread.BeginInvokeOnMainThread(() => IsBusy = true);

                // Utiliser le service au lieu de HttpClient direct
                var details = await _perenualService.GetSpeciesDetailsAsync(_id);

                if (details == null)
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        TitleLabel.Text = "Information indisponible";
                        SciLabel.Text = string.Empty;
                        FamilyLabel.Text = "Famille indisponible";
                        TypeLabel.Text = "Type indisponible";
                        CycleLabel.Text = "Cycle indisponible";
                        WateringLabel.Text = "Arrosage indisponible";
                        SunLabel.Text = "Exposition indisponible";
                        ExtraLabel.Text = string.Empty;
                        PlantImage.Source = null;
                    });

                    _loaded = true;
                    return;
                }

                // Extraire les données du modèle SpeciesDetails
                string common = details.Common_Name ?? "";
                string sci = details.Scientific_Name?.FirstOrDefault() ?? "";
                string family = details.Family ?? "";
                string type = details.Type ?? "";
                string cycle = details.Cycle ?? "";
                string watering = details.Watering ?? "";
                string sunlight = details.Sunlight != null && details.Sunlight.Count > 0 
                    ? string.Join(", ", details.Sunlight) 
                    : "";

                // Image (prend la meilleure dispo)
                string imageUrl = "";
                if (details.Default_Image != null)
                {
                    imageUrl = details.Default_Image.Regular_Url 
                        ?? details.Default_Image.Medium_Url 
                        ?? details.Default_Image.Original_Url 
                        ?? "";
                }

                // Déterminer si l'on n'a vraiment aucune info exploitable
                bool noCoreInfo =
                    string.IsNullOrWhiteSpace(common) &&
                    string.IsNullOrWhiteSpace(sci) &&
                    string.IsNullOrWhiteSpace(family) &&
                    string.IsNullOrWhiteSpace(type) &&
                    string.IsNullOrWhiteSpace(cycle) &&
                    string.IsNullOrWhiteSpace(watering) &&
                    string.IsNullOrWhiteSpace(sunlight) &&
                    string.IsNullOrWhiteSpace(imageUrl);

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (noCoreInfo)
                    {
                        // Cas “aucune donnée utile” → message clair
                        TitleLabel.Text = "Information indisponible";
                        SciLabel.Text = string.Empty;
                        FamilyLabel.Text = string.Empty;
                        TypeLabel.Text = string.Empty;
                        CycleLabel.Text = string.Empty;
                        WateringLabel.Text = string.Empty;
                        SunLabel.Text = string.Empty;
                        ExtraLabel.Text = string.Empty;
                        PlantImage.Source = null;
                    }
                    else
                    {
                        // Fallback champ par champ
                        TitleLabel.Text = string.IsNullOrWhiteSpace(common) ? "Information indisponible" : common;
                        SciLabel.Text = F(sci, "Nom scientifique indisponible");
                        FamilyLabel.Text = F(family, "Famille indisponible");
                        TypeLabel.Text = F(type, "Type indisponible");
                        CycleLabel.Text = F(cycle, "Cycle indisponible");
                        WateringLabel.Text = F(watering, "Arrosage indisponible");
                        SunLabel.Text = F(sunlight, "Exposition indisponible");

                        // ExtraLabel - informations supplémentaires si disponibles
                        ExtraLabel.Text = "";

                        if (!string.IsNullOrWhiteSpace(imageUrl))
                            PlantImage.Source = ImageSource.FromUri(new Uri(imageUrl));
                        else
                            PlantImage.Source = null;
                    }
                });

                _loaded = true;
            }
            catch (OperationCanceledException)
            {
                // navigation rapide → on ignore
            }
            catch (Exception ex)
            {
                // En cas d'erreur inattendue, on montre un fallback visible plutôt que rien
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    TitleLabel.Text = "Information indisponible";
                    SciLabel.Text = string.Empty;
                    FamilyLabel.Text = string.Empty;
                    TypeLabel.Text = string.Empty;
                    CycleLabel.Text = string.Empty;
                    WateringLabel.Text = string.Empty;
                    SunLabel.Text = string.Empty;
                    ExtraLabel.Text = string.Empty;
                    PlantImage.Source = null;
                });

                await DisplayAlert("Erreur", ex.Message, "OK");
            }
            finally
            {
                MainThread.BeginInvokeOnMainThread(() => IsBusy = false);
            }
        }
    }
}
