using zbeubarium_app.Models;   // <-- nouveau : état global (favori)
using zbeubarium_app.Views;

namespace zbeubarium_app.Controllers
{
    public class CultureController
    {
        private readonly List<string> _items = new() { "exemple", "exemple", "exemple", "exemple", "exemple" };

        // stockage des abonnements
        private CulturePage? _attachedPage;
        private Action<string>? _addHandler;
        private Action? _removeHandler;
        private Action? _favoriteHandler;   // <-- nouveau

        public void Attach(CulturePage page)
        {
            // état initial
            page.Render(_items);

            // abonnements existants (+ mémorisation pour Detach)
            _addHandler = name =>
            {
                _items.Add(name);
                page.Render(_items);
            };
            _removeHandler = () =>
            {
                if (_items.Count > 0) _items.RemoveAt(_items.Count - 1);
                page.Render(_items);
            };

            page.AddRequested += _addHandler;
            page.RemoveRequested += _removeHandler;

            // --- ⭐ Favoris : quand l'utilisateur tape sur l'étoile ---
            _favoriteHandler = async () =>
            {
                // demande à la vue d'afficher le sélecteur
                var choice = await page.PickFavoriteAsync(_items);
                if (!string.IsNullOrWhiteSpace(choice))
                    AppState.FavoriteCulture = choice!;
            };
            page.FavoriteRequested += _favoriteHandler;   // <-- abonnement

            _attachedPage = page;
        }

        public void Detach(CulturePage page)
        {
            if (_attachedPage != page) return;

            if (_addHandler != null) page.AddRequested -= _addHandler;
            if (_removeHandler != null) page.RemoveRequested -= _removeHandler;

            if (_favoriteHandler != null) page.FavoriteRequested -= _favoriteHandler; // <-- désabonnement

            _attachedPage = null;
            _addHandler = null;
            _removeHandler = null;
            _favoriteHandler = null;
        }
    }
}
