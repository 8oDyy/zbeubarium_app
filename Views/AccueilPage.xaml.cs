using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel; // MainThread
using System;
using System.Globalization;
using System.Threading.Tasks;
using zbeubarium_app.Services;
using zbeubarium_app.Helpers; // ServiceHelper
using zbeubarium_app.Models; // AppState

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

        // Contrôles MQTT (Actions)
        private const string RelayStateTopic = "pico2w/state/relay";
        private const string CmdTopic = "pico2w/relay/cmd";
        private const string PumpOnCmd = "on1";
        private const string PumpOffCmd = "off1";
        private const string LightOnCmd = "on2";
        private const string LightOffCmd = "off2";
        private const string AllOnCmd = "on";
        private const string AllOffCmd = "off";
        
        private bool _pumpIsOn, _lightIsOn, _allIsOn;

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
            
            // S'abonner aux changements d'AppState
            AppState.FavoriteChanged += OnFavoriteChanged;
            AppState.GrowthPercentageChanged += OnGrowthPercentageChanged;
            
            System.Diagnostics.Debug.WriteLine("[AccueilPage] ✅ Handlers MQTT et AppState enregistrés");
        }
        
        private void OnFavoriteChanged(string? plantName)
        {
            System.Diagnostics.Debug.WriteLine($"[AccueilPage] FavoriteChanged: {plantName}");
            UpdateFavoritePlant(plantName ?? "Aucune plante");
        }
        
        private void OnGrowthPercentageChanged(double percentage)
        {
            System.Diagnostics.Debug.WriteLine($"[AccueilPage] GrowthPercentageChanged: {percentage:F1}%");
            UpdateGrowthProgress(percentage);
        }

        /// <summary>
        /// Met à jour la barre de progression circulaire et le label de pourcentage
        /// </summary>
        public void UpdateGrowthProgress(double percentage)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                // Limiter entre 0 et 100
                percentage = Math.Max(0, Math.Min(100, percentage));
                
                // Mettre à jour la barre de progression
                GrowthProgressBar.Progress = percentage;
                
                // Mettre à jour le label
                GrowthPercentLabel.Text = $"{percentage:F0}%";
                
                System.Diagnostics.Debug.WriteLine($"[AccueilPage] Progression mise à jour: {percentage}%");
            });
        }

        /// <summary>
        /// Met à jour le nom de la plante favorite affichée
        /// </summary>
        public void UpdateFavoritePlant(string plantName)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                FavoriteCultureLabel.Text = string.IsNullOrWhiteSpace(plantName) ? "Aucune plante" : plantName;
            });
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
                }
                else if (topic == "pico2w/state/ldr" || topic == "pico2w/state/light")
                {
                    UpdateLightData(payload);
                }
                else if (topic == RelayStateTopic)
                {
                    UpdateRelayState(payload);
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
                Secret.MqttHost, Secret.MqttPort, Secret.MqttUser, Secret.MqttPass);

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
            
            // Charger les favoris depuis l'API pour mettre à jour AppState
            await LoadFavoritesAsync();
        }
        
        private async Task LoadFavoritesAsync()
        {
            try
            {
                var userId = int.Parse(Preferences.Get("user_id", "0"));
                if (userId <= 0)
                {
                    System.Diagnostics.Debug.WriteLine("[AccueilPage] Utilisateur non connecté");
                    return;
                }

                var azureService = ServiceHelper.GetService<AzureApiService>();
                var plantLibrary = ServiceHelper.GetService<PlantLibraryService>();
                
                // Récupérer les favoris depuis l'API
                var favorites = await azureService.GetFavoritesAsync(userId);
                
                if (favorites.Count == 0)
                {
                    System.Diagnostics.Debug.WriteLine("[AccueilPage] Aucun favori trouvé");
                    UpdateFavoritePlant("Aucune plante");
                    UpdateGrowthProgress(0);
                    return;
                }
                
                // Trier par date d'ajout (le plus ancien en premier)
                var sortedFavorites = favorites
                    .OrderBy(f => f.Date_Ajout)
                    .ToList();
                
                var oldestFavorite = sortedFavorites[0];
                var plantName = oldestFavorite.Nom_Plante.Trim().TrimStart('★').Trim();
                
                // Calculer le pourcentage de croissance
                if (int.TryParse(oldestFavorite.Description, out int daysToMaturity) && 
                    DateTime.TryParse(oldestFavorite.Date_Ajout, out DateTime dateAjout))
                {
                    var growthPercentage = PlantLibraryService.CalculateGrowthPercentage(dateAjout, daysToMaturity);
                    
                    // Mettre à jour via AppState (déclenche les événements)
                    AppState.FavoriteCulture = plantName;
                    AppState.GrowthPercentage = growthPercentage;
                    
                    System.Diagnostics.Debug.WriteLine($"[AccueilPage] Chargé: {plantName}, {growthPercentage:F1}%, Jours: {daysToMaturity}, Date: {dateAjout:dd/MM/yyyy}");
                }
                else
                {
                    // Valeurs par défaut si parsing échoue
                    AppState.FavoriteCulture = plantName;
                    AppState.GrowthPercentage = 0;
                    System.Diagnostics.Debug.WriteLine($"[AccueilPage] Parsing échoué - Description: '{oldestFavorite.Description}', Date: '{oldestFavorite.Date_Ajout}'");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AccueilPage] Erreur chargement favoris: {ex.Message}");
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
            var navPage = new NavigationPage(new ChatPage(_ai))
            {
                BarBackgroundColor = Colors.Transparent,
                BarTextColor = Colors.Transparent
            };
            NavigationPage.SetHasNavigationBar(navPage, false);
            await Navigation.PushModalAsync(navPage);
        }

        private async void OnOpenProfileModal(object? sender, EventArgs e)
        {
            var navPage = new NavigationPage(new ProfilePage())
            {
                BarBackgroundColor = Colors.Transparent,
                BarTextColor = Colors.Transparent
            };
            NavigationPage.SetHasNavigationBar(navPage, false);
            await Navigation.PushModalAsync(navPage);
        }

        async void OnNavTapped(object? sender, TappedEventArgs e)
        {
            if (e?.Parameter is not string route) return;
            SetSelected(route);
            await Shell.Current.GoToAsync($"//{route}");
        }

        void SetSelected(string route)
        {
            NavigationHelper.SetSelectedTab(null, TabAccueil, TabCulture, route);
        }

        // ==================== CONTRÔLES MQTT ====================

        private async void OnToggleWaterTapped(object? sender, EventArgs e)
        {
            _pumpIsOn = !_pumpIsOn;
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (WaterStateLabel != null) WaterStateLabel.Text = _pumpIsOn ? "ON" : "OFF";
            });
            await PublishCommandAsync(_pumpIsOn ? PumpOnCmd : PumpOffCmd);
        }

        private async void OnToggleLightTapped(object? sender, EventArgs e)
        {
            _lightIsOn = !_lightIsOn;
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (LightStateLabel != null) LightStateLabel.Text = _lightIsOn ? "ON" : "OFF";
            });
            await PublishCommandAsync(_lightIsOn ? LightOnCmd : LightOffCmd);
        }

        private async void OnToggleAllTapped(object? sender, EventArgs e)
        {
            _allIsOn = !_allIsOn;
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (AllStateLabel != null) AllStateLabel.Text = _allIsOn ? "ON" : "OFF";
            });
            await PublishCommandAsync(_allIsOn ? AllOnCmd : AllOffCmd);

            _pumpIsOn = _allIsOn;
            _lightIsOn = _allIsOn;
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (WaterStateLabel != null) WaterStateLabel.Text = _pumpIsOn ? "ON" : "OFF";
                if (LightStateLabel != null) LightStateLabel.Text = _lightIsOn ? "ON" : "OFF";
            });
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

        private void UpdateRelayState(string json)
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                var root = doc.RootElement;

                bool rel1 = root.TryGetProperty("rel1", out var p1) &&
                            (p1.ValueKind is System.Text.Json.JsonValueKind.True or System.Text.Json.JsonValueKind.False) && p1.GetBoolean();
                bool rel2 = root.TryGetProperty("rel2", out var p2) &&
                            (p2.ValueKind is System.Text.Json.JsonValueKind.True or System.Text.Json.JsonValueKind.False) && p2.GetBoolean();

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    _pumpIsOn = rel1;
                    _lightIsOn = rel2;
                    _allIsOn = rel1 && rel2;

                    if (WaterStateLabel != null) WaterStateLabel.Text = _pumpIsOn ? "ON" : "OFF";
                    if (LightStateLabel != null) LightStateLabel.Text = _lightIsOn ? "ON" : "OFF";
                    if (AllStateLabel != null) AllStateLabel.Text = _allIsOn ? "ON" : "OFF";
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[UpdateRelayState ERROR] {ex.Message}");
            }
        }

        // ==================== SCROLL OPACITY ====================

        private void OnScrolled(object? sender, ScrolledEventArgs e)
        {
            if (CircleContainer == null) return;

            // Calculer l'opacité basée sur la position de scroll
            // Le cercle disparaît progressivement entre 0 et 280px de scroll
            var scrollY = e.ScrollY;
            var maxScroll = 280.0; // Hauteur du BoxView transparent
            
            // Opacité de 1 à 0 quand on scroll de 0 à 280
            var opacity = Math.Max(0, 1 - (scrollY / maxScroll));
            
            CircleContainer.Opacity = opacity;
        }
    }
}