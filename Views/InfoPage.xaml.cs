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
        private static readonly HttpClient _http = new() { BaseAddress = new Uri("https://perenual.com/api/") };
        private readonly string _apiKey = Secrets.PerenualKey; // ← ta clé (déjà utilisée côté contrôleur)
        private bool _loaded;
        private CancellationTokenSource? _cts;

        public InfoPage(int id)
        {
            InitializeComponent();
            _id = id;
            Title = "Informations plante";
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

        private static string F(string? value, string fallback) =>
            string.IsNullOrWhiteSpace(value) ? fallback : value!;

        private async Task LoadAsync()
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                await DisplayAlert("Clé manquante", "Secrets.PerenualKey est vide. Renseigne ta clé Perenual.", "OK");
                return;
            }

            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;

            try
            {
                MainThread.BeginInvokeOnMainThread(() => IsBusy = true);

                var url = $"species/details/{_id}?key={Uri.EscapeDataString(_apiKey)}";
                using var res = await _http.GetAsync(url, ct);

                // Gestion 404 propre → on affiche directement les fallback
                if (res.StatusCode == HttpStatusCode.NotFound)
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

                    // Option UX : alerte douce (décommente si tu veux)
                    // await DisplayAlert("Info", "Informations indisponibles pour cette plante.", "OK");

                    _loaded = true;
                    return;
                }

                res.EnsureSuccessStatusCode();

                using var stream = await res.Content.ReadAsStreamAsync(ct);
                using var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
                var root = json.RootElement;

                string common = root.TryGetProperty("common_name", out var cn) ? cn.GetString() ?? "" : "";
                string sci = "";
                if (root.TryGetProperty("scientific_name", out var sn) && sn.ValueKind == JsonValueKind.Array && sn.GetArrayLength() > 0)
                    sci = sn[0].GetString() ?? "";

                string family = root.TryGetProperty("family", out var fam) ? fam.GetString() ?? "" : "";
                string type = root.TryGetProperty("type", out var typ) ? typ.GetString() ?? "" : "";
                string cycle = root.TryGetProperty("cycle", out var cyc) ? cyc.GetString() ?? "" : "";

                string watering = root.TryGetProperty("watering", out var wat) ? wat.GetString() ?? "" : "";

                string sunlight = "";
                if (root.TryGetProperty("sunlight", out var sun))
                {
                    if (sun.ValueKind == JsonValueKind.Array)
                        sunlight = string.Join(", ", sun.EnumerateArray().Select(s => s.GetString() ?? "").Where(s => !string.IsNullOrWhiteSpace(s)));
                    else
                        sunlight = sun.GetString() ?? "";
                }

                // Image (prend la meilleure dispo)
                string imageUrl = "";
                if (root.TryGetProperty("default_image", out var img) && img.ValueKind == JsonValueKind.Object)
                {
                    if (img.TryGetProperty("regular_url", out var reg)) imageUrl = reg.GetString() ?? imageUrl;
                    if (string.IsNullOrWhiteSpace(imageUrl) && img.TryGetProperty("medium_url", out var med)) imageUrl = med.GetString() ?? imageUrl;
                    if (string.IsNullOrWhiteSpace(imageUrl) && img.TryGetProperty("original_url", out var org)) imageUrl = org.GetString() ?? imageUrl;
                }

                // Extra : care_level, watering_period, soil, pruning_month
                string care = root.TryGetProperty("care_level", out var cl) ? cl.GetString() ?? "" : "";
                string wateringPeriod = root.TryGetProperty("watering_period", out var wp) ? wp.GetString() ?? "" : "";
                string soil = root.TryGetProperty("soil", out var soilEl) ? soilEl.GetString() ?? "" : "";
                string pruning = "";
                if (root.TryGetProperty("pruning_month", out var pm) && pm.ValueKind == JsonValueKind.Array)
                    pruning = string.Join(", ", pm.EnumerateArray().Select(m => m.GetString() ?? "").Where(m => !string.IsNullOrWhiteSpace(m)));

                // Déterminer si l'on n'a vraiment aucune info exploitable
                bool noCoreInfo =
                    string.IsNullOrWhiteSpace(common) &&
                    string.IsNullOrWhiteSpace(sci) &&
                    string.IsNullOrWhiteSpace(family) &&
                    string.IsNullOrWhiteSpace(type) &&
                    string.IsNullOrWhiteSpace(cycle) &&
                    string.IsNullOrWhiteSpace(watering) &&
                    string.IsNullOrWhiteSpace(sunlight) &&
                    string.IsNullOrWhiteSpace(care) &&
                    string.IsNullOrWhiteSpace(wateringPeriod) &&
                    string.IsNullOrWhiteSpace(soil) &&
                    string.IsNullOrWhiteSpace(pruning) &&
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

                        // ExtraLabel compact
                        var parts = new[]
                        {
                            string.IsNullOrWhiteSpace(care) ? null : $"Entretien : {care}",
                            string.IsNullOrWhiteSpace(wateringPeriod) ? null : $"Période d’arrosage : {wateringPeriod}",
                            string.IsNullOrWhiteSpace(soil) ? null : $"Sol : {soil}",
                            string.IsNullOrWhiteSpace(pruning) ? null : $"Taille (mois) : {pruning}"
                        }.Where(p => p != null);

                        ExtraLabel.Text = parts.Any() ? string.Join(" • ", parts) : "";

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
