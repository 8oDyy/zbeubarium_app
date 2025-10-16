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
        private readonly string _apiKey;

        // État d'affichage (juste des titres)
        private readonly List<string> _items = new();

        // Suggestions locales (0 token)
        private static readonly string[] Suggestions =
        {
            "Radish", "Tomato", "Cucumber", "Lettuce", "Strawberry", "Basil"
        };

        // Contrôle de concurrence: 1 seul appel à la fois
        private readonly SemaphoreSlim _gate = new(1, 1);
        private CancellationTokenSource? _cts;
        private bool _busy;

        public CultureController(PerenualApiService perenualService, AzureApiService azureService)
        {
            _perenualService = perenualService;
            _azureService = azureService;
            _apiKey = Secret.PerenualKey; // ← ta clé déjà utilisée ailleurs
        }

        public void Attach(CulturePage view)
        {
            _view = view;
            if (_wired) return;

            // événements existants de ta page
            view.AddRequested += OnAdd;
            view.ItemFavoriteRequested += OnItemFavorite;
            view.ItemDeleteRequested += OnItemDelete;
            view.ItemReordered += OnItemsReordered;

            // nouveaux / déjà présents côté page
            view.SearchRequested += OnSearch;
            view.ItemInfoRequested += name => _ = RunSingleFlightAsync(ct => OnItemInfoAsync(name, ct));

            _wired = true;

            // Charger les favoris depuis l'API
            _ = LoadFavoritesFromApiAsync();

            // --- Synchronisation avec le favori global ---
            AppState.FavoriteChanged += OnGlobalFavoriteChanged;
        }

        private void OnGlobalFavoriteChanged(string? _)
        {
            UpdateStarsFromAppState();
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
                
                _items.Clear();
                foreach (var fav in favorites)
                {
                    // Nettoyer le nom (enlever les étoiles si présentes)
                    var cleanName = fav.Nom_Plante.TrimStart('★', ' ');
                    _items.Add(cleanName);
                }

                // Le premier élément est le favori affiché sur la page d'accueil
                if (_items.Count > 0)
                {
                    AppState.FavoriteCulture = _items[0];
                    System.Diagnostics.Debug.WriteLine($"[Culture] Favori défini: {_items[0]}");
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
            view.ItemFavoriteRequested -= OnItemFavorite;
            view.ItemDeleteRequested -= OnItemDelete;
            view.ItemReordered -= OnItemsReordered;

            view.SearchRequested -= OnSearch;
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

                // Ajouter dans l'API
                bool success = await _azureService.AddFavoriteAsync(
                    userId,
                    clean,
                    $"Culture ajoutée le {DateTime.Now:dd/MM/yyyy}",
                    "https://example.com/plante.jpg"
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

                System.Diagnostics.Debug.WriteLine($"[Culture] Plante '{clean}' ajoutée");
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



        private async void OnItemFavorite(string title)
        {
            var idx = _items.FindIndex(x => string.Equals(x, title, StringComparison.OrdinalIgnoreCase));
            if (idx < 0) return;

            var item = _items[idx].TrimStart('★', ' ');
            _items.RemoveAt(idx);
            _items.Insert(0, "★ " + item);

            AppState.FavoriteCulture = item;
            _view?.ShowItems(_items);

            try
            {
                var userId = int.Parse(Preferences.Get("user_id", "0"));
                if (userId <= 0)
                {
                    _view?.ShowBanner(true, "Utilisateur non connecté (aucun ID trouvé).");
                    return;
                }

                // --- 1️⃣ Récupérer le favori actuel depuis Azure ---
                var current = await _azureService.GetCurrentFavoriteAsync(userId);
                if (current != null)
                {
                    // --- 2️⃣ Supprimer l'ancien favori ---
                    await _azureService.DeleteFavoriteAsync(current.Id_Favori);
                    System.Diagnostics.Debug.WriteLine($"[Favori] Ancien favori supprimé: {current.Nom_Plante}");
                }

                // --- 3️⃣ Ajouter le nouveau favori ---
                bool ok = await _azureService.AddFavoriteAsync(
                    userId,
                    item,
                    "Nouvelle culture favorite choisie",
                    "https://example.com/plante.jpg"
                );

                if (!ok)
                    _view?.ShowBanner(true, "Erreur lors de l’enregistrement du favori.");
                else
                    _view?.ShowBanner(false, $"« {item} » enregistré comme favori !");
            }
            catch (Exception ex)
            {
                _view?.ShowBanner(true, $"Serveur injoignable ({ex.Message})");
            }
        }
        private void UpdateStarsFromAppState()
        {
            var fav = AppState.FavoriteCulture;
            if (_items.Count == 0)
            {
                _view?.ShowItems(_items);
                return;
            }

            // Enlève toutes les étoiles, remets les titres "propres"
            for (int i = 0; i < _items.Count; i++)
                _items[i] = _items[i].Trim().TrimStart('★', ' ');

            if (!string.IsNullOrWhiteSpace(fav))
            {
                var idx = _items.FindIndex(x => x.Equals(fav, StringComparison.OrdinalIgnoreCase));
                if (idx >= 0)
                {
                    var item = _items[idx];
                    _items.RemoveAt(idx);
                    _items.Insert(0, "★ " + item);
                }
            }

            _view?.ShowItems(_items);
        }

        /// <summary>
        /// Gère le réordonnancement des items (drag & drop)
        /// </summary>
        private async void OnItemsReordered(List<string> orderedNames)
        {
            try
            {
                // Mettre à jour la liste locale
                _items.Clear();
                _items.AddRange(orderedNames);

                // Le premier élément devient le favori
                if (orderedNames.Count > 0)
                {
                    var newFavorite = orderedNames[0];
                    AppState.FavoriteCulture = newFavorite;

                    // Mettre à jour dans l'API
                    var userId = int.Parse(Preferences.Get("user_id", "0"));
                    if (userId > 0)
                    {
                        var current = await _azureService.GetCurrentFavoriteAsync(userId);
                        if (current != null)
                        {
                            await _azureService.DeleteFavoriteAsync(current.Id_Favori);
                        }

                        await _azureService.AddFavoriteAsync(
                            userId,
                            newFavorite,
                            "Favori mis à jour par réorganisation",
                            "https://example.com/plante.jpg"
                        );
                    }
                }

                _view?.ShowItems(_items);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Culture] Erreur réorganisation: {ex.Message}");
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
        // Recherche / pagination (désactivées pour économiser)
        // =======================
        private async void OnSearch(string? _)
        {
            if (_view is null) return;
            await _view.DisplayAlert("Recherche désactivée",
                "Pour éviter de consommer le quota, la recherche est désactivée. Utilise « Ajouter » puis « Info ». ",
                "OK");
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
