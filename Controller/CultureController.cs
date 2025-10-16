using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using zbeubarium_app.Services;
using zbeubarium_app.Views;
using zbeubarium_app.Models;

namespace zbeubarium_app.Controllers
{
    public class CultureController
    {
        private CulturePage? _view;
        private bool _wired;

        // Services injectés
        private readonly PerenualApiService _perenualService;
        private readonly AzureApiService _azureService;
        private readonly PlantLibraryService _plantLibrary;
        private readonly string _apiKey;

        // État d'affichage (juste des titres)
        private readonly List<string> _items = new();

        // Contrôle de concurrence: 1 seul appel à la fois
        private readonly SemaphoreSlim _gate = new(1, 1);
        private CancellationTokenSource? _cts;
        private bool _busy;

        public CultureController(PerenualApiService perenualService, AzureApiService azureService, PlantLibraryService plantLibrary)
        {
            _perenualService = perenualService;
            _azureService = azureService;
            _plantLibrary = plantLibrary;
            _apiKey = Secret.PerenualKey; // ← ta clé déjà utilisée ailleurs
        }

        public void Attach(CulturePage view)
        {
            _view = view;
            if (_wired) return;

            // Événements de la page
            view.AddRequested += OnAdd;
            view.ItemDeleteRequested += OnItemDelete;
            view.ItemInfoRequested += name => _ = RunSingleFlightAsync(ct => OnItemInfoAsync(name, ct));

            _wired = true;

            // Charger les favoris depuis l'API
            _ = LoadFavoritesFromApiAsync();

            // --- Synchronisation avec le favori global ---
            AppState.FavoriteChanged += OnGlobalFavoriteChanged;
        }

        private void OnGlobalFavoriteChanged(string? _)
        {
            // Plus besoin de mettre à jour les étoiles
        }

        /// <summary>
        /// Charge les favoris depuis l'API au démarrage
        /// </summary>
        private async Task LoadFavoritesFromApiAsync()
        {
            try
            {
                _view?.ShowLoading(true);

                var userId = int.Parse(Preferences.Get("user_id", "0"));
                if (userId <= 0)
                {
                    System.Diagnostics.Debug.WriteLine("[Culture] Utilisateur non connecté, pas de chargement API");
                    _items.Clear();
                    _view?.ShowItems(_items);
                    return;
                }

                // Récupérer les favoris depuis l'API
                var favorites = await _azureService.GetFavoritesAsync(userId);
                
                // Trier par date d'ajout (le plus ancien en premier)
                var sortedFavorites = favorites
                    .OrderBy(f => f.Date_Ajout)
                    .ToList();
                
                _items.Clear();
                foreach (var fav in sortedFavorites)
                {
                    // Nettoyer le nom (enlever les étoiles si présentes)
                    var cleanName = fav.Nom_Plante.TrimStart('★', ' ');
                    _items.Add(cleanName);
                }

                // Le premier élément (le plus ancien) est affiché sur la page d'accueil
                if (sortedFavorites.Count > 0)
                {
                    var oldestFavorite = sortedFavorites[0];
                    
                    // Calculer le pourcentage de croissance
                    if (int.TryParse(oldestFavorite.Description, out int daysToMaturity) && 
                        DateTime.TryParse(oldestFavorite.Date_Ajout, out DateTime dateAjout))
                    {
                        var growthPercentage = PlantLibraryService.CalculateGrowthPercentage(dateAjout, daysToMaturity);
                        
                        // Mettre à jour via AppState (déclenche les événements)
                        AppState.FavoriteCulture = _items[0];
                        AppState.GrowthPercentage = growthPercentage;
                        
                        System.Diagnostics.Debug.WriteLine($"[Culture] Plante: {_items[0]}, Progression: {growthPercentage:F1}%, Jours: {daysToMaturity}, Date: {dateAjout:dd/MM/yyyy}");
                    }
                    else
                    {
                        // Valeurs par défaut si parsing échoue
                        AppState.FavoriteCulture = _items[0];
                        AppState.GrowthPercentage = 0;
                        System.Diagnostics.Debug.WriteLine($"[Culture] Impossible de parser Description='{oldestFavorite.Description}' ou Date='{oldestFavorite.Date_Ajout}'");
                    }
                }

                _view?.ShowItems(_items);
                _view?.ShowSelection(null);

                System.Diagnostics.Debug.WriteLine($"[Culture] {_items.Count} favoris chargés depuis l'API");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Culture] Erreur chargement favoris: {ex.Message}");
                _view?.ShowBanner(true, "Impossible de charger les favoris depuis le serveur");
            }
            finally
            {
                _view?.ShowLoading(false);
            }
        }

        public void Detach(CulturePage view)
        {
            if (!_wired) return;

            view.AddRequested -= OnAdd;
            view.ItemDeleteRequested -= OnItemDelete;
            view.ItemInfoRequested -= name => _ = RunSingleFlightAsync(ct => OnItemInfoAsync(name, ct));

            AppState.FavoriteChanged -= OnGlobalFavoriteChanged;

            _wired = false;
            _view = null;
        }

        // =======================
        // UI locales + API
        // =======================
        private async void OnAdd(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            var clean = name.Trim().TrimStart('★', ' ');

            try
            {
                _view?.ShowLoading(true);

                var userId = int.Parse(Preferences.Get("user_id", "0"));
                if (userId <= 0)
                {
                    _view?.ShowBanner(true, "Utilisateur non connecté");
                    return;
                }

                // Rechercher la plante dans la bibliothèque locale
                var plantData = await _plantLibrary.GetPlantByNameAsync(clean);
                
                string description;
                if (plantData != null)
                {
                    // Stocker days_to_maturity dans description (en string)
                    description = plantData.DaysToMaturity.ToString();
                    System.Diagnostics.Debug.WriteLine($"[Culture] Plante trouvée: {plantData.Name}, Jours: {plantData.DaysToMaturity}");
                }
                else
                {
                    // Plante non trouvée dans la bibliothèque, valeur par défaut
                    description = "60"; // 60 jours par défaut
                    System.Diagnostics.Debug.WriteLine($"[Culture] Plante '{clean}' non trouvée dans la bibliothèque, utilisation de 60 jours par défaut");
                }

                // Ajouter dans l'API avec name dans Nom_Plante et days_to_maturity dans Description
                bool success = await _azureService.AddFavoriteAsync(
                    userId,
                    clean, // name -> Nom_Plante
                    description, // days_to_maturity -> Description
                    plantData?.ImageUrl ?? "https://example.com/plante.jpg"
                );

                if (!success)
                {
                    _view?.ShowBanner(true, "Erreur lors de l'ajout de la plante");
                    return;
                }

                // Ajouter localement
                _items.Add(clean);
                _view?.ShowItems(_items);
                _view?.ShowSelection(clean);
                _view?.ShowBanner(false, $"« {clean} » ajouté avec succès !");

                System.Diagnostics.Debug.WriteLine($"[Culture] Plante '{clean}' ajoutée avec {description} jours");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Culture] Erreur ajout: {ex.Message}");
                _view?.ShowBanner(true, $"Erreur: {ex.Message}");
            }
            finally
            {
                _view?.ShowLoading(false);
            }
        }




        private async void OnItemDelete(string title)
        {
            var normalized = title.TrimStart('★', ' ');
            var idx = _items.FindIndex(x =>
                string.Equals(x.TrimStart('★', ' '), normalized, StringComparison.OrdinalIgnoreCase));
            if (idx < 0) return;

            try
            {
                _view?.ShowLoading(true);

                var userId = int.Parse(Preferences.Get("user_id", "0"));
                if (userId <= 0)
                {
                    _view?.ShowBanner(true, "Utilisateur non connecté");
                    return;
                }

                // Récupérer tous les favoris pour trouver l'ID
                var favorites = await _azureService.GetFavoritesAsync(userId);
                var favoriteToDelete = favorites.FirstOrDefault(f => 
                    f.Nom_Plante.Equals(normalized, StringComparison.OrdinalIgnoreCase));

                if (favoriteToDelete == null)
                {
                    _view?.ShowBanner(true, "Favori introuvable sur le serveur");
                    return;
                }

                // Supprimer de l'API
                bool success = await _azureService.DeleteFavoriteAsync(favoriteToDelete.Id_Favori);

                if (!success)
                {
                    _view?.ShowBanner(true, "Erreur lors de la suppression");
                    return;
                }

                // Supprimer localement
                _items.RemoveAt(idx);

                if (AppState.FavoriteCulture != null &&
                    string.Equals(AppState.FavoriteCulture, normalized, StringComparison.OrdinalIgnoreCase))
                    AppState.FavoriteCulture = null;

                _view?.ShowItems(_items);
                _view?.ShowBanner(false, $"« {normalized} » supprimé avec succès !");

                System.Diagnostics.Debug.WriteLine($"[Culture] Plante '{normalized}' supprimée");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Culture] Erreur suppression: {ex.Message}");
                _view?.ShowBanner(true, $"Erreur: {ex.Message}");
            }
            finally
            {
                _view?.ShowLoading(false);
            }
        }



        // =======================
        // Single-flight helper
        // =======================
        private async Task RunSingleFlightAsync(Func<CancellationToken, Task> action)
        {
            if (_busy) return;
            _busy = true;

            _cts?.Cancel();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;

            await _gate.WaitAsync();
            try
            {
                _view?.ShowLoading(true);
                await action(ct);
            }
            catch (OperationCanceledException) { /* clic trop rapide → ignoré */ }
            catch (Exception ex)
            {
                if (_view != null) await _view.DisplayAlert("Erreur API", ex.Message, "OK");
            }
            finally
            {
                _view?.ShowLoading(false);
                _gate.Release();
                _busy = false;
            }
        }

        // =======================
        // INFO (1 seul appel API)
        // =======================
        private async Task OnItemInfoAsync(string title, CancellationToken ct)
        {
            if (_view is null) return;

            var name = title.Trim().TrimStart('★', ' ');
            if (string.IsNullOrWhiteSpace(name))
            {
                await _view.DisplayAlert("Info", "Élément invalide.", "OK");
                return;
            }

            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                await _view.DisplayAlert("Clé manquante",
                    "Secret.PerenualKey est vide. Renseigne ta clé Perenual.", "OK");
                return;
            }

            try
            {
                // 1) Recherche 1 seul résultat pour récupérer l'ID via le service
                var searchResult = await _perenualService.GetSpeciesListAsync(query: name, page: 1);
                
                if (searchResult?.Data == null || searchResult.Data.Count == 0)
                {
                    await _view.DisplayAlert("Aucune donnée", $"Aucun résultat pour « {name} ».", "OK");
                    return;
                }

                var firstItem = searchResult.Data[0];
                var id = firstItem.Id;
                if (id <= 0)
                {
                    await _view.DisplayAlert("Aucune donnée", $"Identifiant introuvable pour « {name} ».", "OK");
                    return;
                }

                // 2) Navigation vers la page info (c'est elle qui chargera les détails)
                var perenualService = _perenualService;
                await _view.Navigation.PushAsync(new InfoPage(id, perenualService));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Culture] Erreur OnItemInfoAsync: {ex.Message}");
                await _view.DisplayAlert("Erreur", 
                    $"Impossible de charger les informations pour « {name} ».\n\nErreur: {ex.Message}", 
                    "OK");
                // Ne pas laisser l'exception remonter pour éviter que la plante disparaisse
            }
        }

        // =======================
        // Test bout-en-bout (optionnel)
        // =======================
        public async Task SmokeTestAsync()
        {
            if (_view is null) return;

            try
            {
                await _view.DisplayAlert("Test contrôleur",
                    "Le contrôleur répond. Clique sur un item puis « Info » pour tester l'API (per_page=1).",
                    "OK");
            }
            catch (Exception ex)
            {
                await _view.DisplayAlert("Test — Échec", ex.Message, "OK");
            }
        }
    }
}
