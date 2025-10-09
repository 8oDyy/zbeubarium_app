using System;
using System.Collections.Generic;
using System.Linq;
using zbeubarium_app.Models;
using zbeubarium_app.Views;

namespace zbeubarium_app.Controllers
{
    public class CultureController
    {
        private readonly List<string> _items = new()
        {
            "radis", "salade", "basilic"
        };

        private CulturePage? _view;
        private bool _wired;

        public void Attach(CulturePage view)
        {
            _view = view;

            if (_wired) return; // idempotent

            // Abonnements aux événements de la vue
            view.AddRequested += OnAdd;
            view.RemoveRequested += OnRemove;
            view.FavoriteRequested += OnFavorite; // bouton ★ global

            view.ItemFavoriteRequested += OnItemFavorite;
            view.ItemDeleteRequested += OnItemDelete;

            _wired = true;

            // Pousse l'état initial
            _view.Render(_items);
        }

        public void Detach(CulturePage view)
        {
            if (!_wired) return;

            view.AddRequested -= OnAdd;
            view.RemoveRequested -= OnRemove;
            view.FavoriteRequested -= OnFavorite;

            view.ItemFavoriteRequested -= OnItemFavorite;
            view.ItemDeleteRequested -= OnItemDelete;

            _wired = false;
            _view = null;
        }

        // === Handlers ===

        private void OnAdd(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;

            _items.Add(name.Trim());
            _view?.Render(_items);
        }

        private void OnRemove()
        {
            if (_items.Count > 0)
            {
                _items.RemoveAt(_items.Count - 1);
                _view?.Render(_items);
            }
        }

        private void OnFavorite()
        {
            // Bouton ★ global (si tu veux gérer un favori général plus tard)
            if (_items.Count == 0) return;
            var first = _items[0];
            AppState.FavoriteCulture = first.TrimStart('★', ' ');
        }

        private void OnItemFavorite(string title)
        {
            // Recherche de l’élément cliqué
            var idx = _items.FindIndex(x => string.Equals(x, title, StringComparison.OrdinalIgnoreCase));
            if (idx < 0) return;

            var item = _items[idx];

            // Retire et remonte en haut
            _items.RemoveAt(idx);
            _items.Insert(0, "★ " + item.TrimStart('★', ' '));

            // Met à jour le favori global pour AppState
            AppState.FavoriteCulture = item.TrimStart('★', ' ');

            // Rafraîchit la vue
            _view?.Render(_items);
        }

        private void OnItemDelete(string title)
        {
            var normalized = title.TrimStart('★', ' ');

            var idx = _items.FindIndex(x =>
                string.Equals(x.TrimStart('★', ' '), normalized, StringComparison.OrdinalIgnoreCase));

            if (idx >= 0)
            {
                var deletedItem = _items[idx];
                _items.RemoveAt(idx);

                // Si on supprime le favori actuel, on le réinitialise
                if (AppState.FavoriteCulture != null &&
                    string.Equals(AppState.FavoriteCulture, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    AppState.FavoriteCulture = null;
                }

                _view?.Render(_items);
            }
        }
    }
}
