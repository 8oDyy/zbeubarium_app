using zbeubarium_app.Views;

namespace zbeubarium_app.Controllers;

public class CultureController
{
    private readonly List<string> _items = new() { "exemple", "exemple", "exemple", "exemple", "exemple" };

    public void Attach(CulturePage page)
    {
        // état initial
        page.Render(_items);

        // abonnements
        page.AddRequested += OnAddRequested;
        page.RemoveRequested += OnRemoveRequested;

        // handlers locaux
        void OnAddRequested(string name)
        {
            _items.Add(name);
            page.Render(_items);
        }

        void OnRemoveRequested()
        {
            if (_items.Count > 0) _items.RemoveAt(_items.Count - 1);
            page.Render(_items);
        }

        // garde les handlers accessibles pour Detach
        _addHandler = OnAddRequested;
        _removeHandler = OnRemoveRequested;
        _attachedPage = page;
    }

    public void Detach(CulturePage page)
    {
        if (_attachedPage == page)
        {
            page.AddRequested -= _addHandler;
            page.RemoveRequested -= _removeHandler;
            _attachedPage = null;
            _addHandler = null;
            _removeHandler = null;
        }
    }

    // --- stockage des abonnements pour Detach ---
    private CulturePage? _attachedPage;
    private Action<string>? _addHandler;
    private Action? _removeHandler;
}
