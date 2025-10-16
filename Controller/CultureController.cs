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

        // API (utilisé seulement si on clique "Info")
        private readonly HttpClient _http;
        private readonly string _apiKey;

        // État d’affichage (juste des titres)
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

        public CultureController()
        {
            _http = new HttpClient { BaseAddress = new Uri("https://perenual.com/api/") };
            _apiKey = Secrets.PerenualKey; // ← ta clé déjà utilisée ailleurs
        }

        public void Attach(CulturePage view)
        {
            _view = view;
            if (_wired) return;

            // événements existants de ta page
            view.AddRequested += OnAdd;
            view.RemoveRequested += OnRemove;
            view.FavoriteRequested += OnFavorite;
            view.ItemFavoriteRequested += OnItemFavorite;
            view.ItemDeleteRequested += OnItemDelete;

            // nouveaux / déjà présents côté page
            view.SearchRequested += OnSearch;     // on désactive pour économiser
            view.PrevPageRequested += OnPrevPage;   // idem
            view.NextPageRequested += OnNextPage;   // idem
            view.ItemInfoRequested += name => _ = RunSingleFlightAsync(ct => OnItemInfoAsync(name, ct));

            _wired = true;

            _items.Clear();
            _items.AddRange(AppState.Cultures);
            _view.ShowItems(_items);
            _view.SetPageLabel(_items.Count == 0 ? "Aucune culture pour le moment" : "Cultures enregistrées");
            _view.ShowSelection(null);
            _view.ShowInfo("Ajoute une culture avec le bouton « + » pour commencer !");

            // --- Synchronisation avec le favori global ---
            AppState.FavoriteChanged += OnGlobalFavoriteChanged;
            UpdateStarsFromAppState();
        }

        private void OnGlobalFavoriteChanged(string? _)
        {
            UpdateStarsFromAppState();
        }


        public void Detach(CulturePage view)
        {
            if (!_wired) return;

            view.AddRequested -= OnAdd;
            view.RemoveRequested -= OnRemove;
            view.FavoriteRequested -= OnFavorite;
            view.ItemFavoriteRequested -= OnItemFavorite;
            view.ItemDeleteRequested -= OnItemDelete;

            view.SearchRequested -= OnSearch;
            view.PrevPageRequested -= OnPrevPage;
            view.NextPageRequested -= OnNextPage;
            view.ItemInfoRequested -= name => _ = RunSingleFlightAsync(ct => OnItemInfoAsync(name, ct));

            AppState.FavoriteChanged -= OnGlobalFavoriteChanged;

            _wired = false;
            _view = null;
        }

        // =======================
        // UI locales (0 token)
        // =======================
        private void OnAdd(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            var clean = name.Trim().TrimStart('★', ' ');

            AppState.AddCulture(clean);

            _items.Clear();
            _items.AddRange(AppState.Cultures);
            _view?.ShowItems(_items);
            _view?.SetPageLabel("Cultures enregistrées");
            _view?.ShowSelection(clean);
        }


        private void OnRemove()
        {
            if (AppState.Cultures.Count == 0) return;
            var last = AppState.Cultures.Last();
            AppState.RemoveCulture(last);

            _items.Clear();
            _items.AddRange(AppState.Cultures);
            _view?.ShowItems(_items);
        }


        private void OnFavorite()
        {
            if (_items.Count == 0) return;
            AppState.FavoriteCulture = _items[0].TrimStart('★', ' ');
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
                var azure = new AzureApiService();
                var userId = int.Parse(Preferences.Get("user_id", "0"));
                if (userId <= 0)
                {
                    _view?.ShowBanner(true, "Utilisateur non connecté (aucun ID trouvé).");
                    return;
                }

                // --- 1️⃣ Récupérer le favori actuel depuis Azure ---
                var current = await azure.GetCurrentFavoriteAsync(userId);
                if (current != null)
                {
                    // --- 2️⃣ Supprimer l'ancien favori ---
                    await azure.DeleteFavoriteAsync(current.Id_Favori);
                    System.Diagnostics.Debug.WriteLine($"[Favori] Ancien favori supprimé: {current.Nom_Plante}");
                }

                // --- 3️⃣ Ajouter le nouveau favori ---
                bool ok = await azure.AddFavoriteAsync(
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

            // Enlève toutes les étoiles, remets les titres “propres”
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

        private void OnItemDelete(string title)
        {
            var normalized = title.TrimStart('★', ' ');
            var idx = _items.FindIndex(x =>
                string.Equals(x.TrimStart('★', ' '), normalized, StringComparison.OrdinalIgnoreCase));

            if (idx < 0) return;

            _items.RemoveAt(idx);

            if (AppState.FavoriteCulture != null &&
                string.Equals(AppState.FavoriteCulture, normalized, StringComparison.OrdinalIgnoreCase))
                AppState.FavoriteCulture = null;

            _view?.ShowItems(_items);               // ← remplace Render(...)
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

        private async void OnPrevPage()
        {
            if (_view is null) return;
            await _view.DisplayAlert("Pagination désactivée",
                "On reste sur la sélection locale pour économiser le quota.", "OK");
        }

        private async void OnNextPage()
        {
            if (_view is null) return;
            await _view.DisplayAlert("Pagination désactivée",
                "On reste sur la sélection locale pour économiser le quota.", "OK");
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
                    "Secrets.PerenualKey est vide. Renseigne ta clé Perenual.", "OK");
                return;
            }

            // 1) Recherche 1 seul résultat pour récupérer l'ID (per_page=1)
            var searchUrl =
                $"species-list?key={Uri.EscapeDataString(_apiKey)}&q={Uri.EscapeDataString(name)}&page=1&per_page=1";

            using var sRes = await _http.GetAsync(searchUrl, ct);
            sRes.EnsureSuccessStatusCode();

            using var sStream = await sRes.Content.ReadAsStreamAsync(ct);
            using var sJson = await JsonDocument.ParseAsync(sStream, cancellationToken: ct);

            if (!sJson.RootElement.TryGetProperty("data", out var arr) || arr.GetArrayLength() == 0)
            {
                await _view.DisplayAlert("Aucune donnée", $"Aucun résultat pour « {name} ».", "OK");
                return;
            }

            var item = arr[0];
            var id = item.TryGetProperty("id", out var idEl) ? idEl.GetInt32() : 0;
            if (id <= 0)
            {
                await _view.DisplayAlert("Aucune donnée", $"Identifiant introuvable pour « {name} ».", "OK");
                return;
            }

            // 2) Navigation vers la page info (c’est elle qui chargera les détails)
            await _view.Navigation.PushAsync(new InfoPage(id));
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
                    "Le contrôleur répond. Clique sur un item puis « Info » pour tester l’API (per_page=1).",
                    "OK");
            }
            catch (Exception ex)
            {
                await _view.DisplayAlert("Test — Échec", ex.Message, "OK");
            }
        }
    }
}
