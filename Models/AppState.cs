namespace zbeubarium_app.Models;

public static class AppState
{
    private static string? _favorite;
    public static string? FavoriteCulture
    {
        get => _favorite;
        set
        {
            if (_favorite == value) return;
            _favorite = value;
            FavoriteChanged?.Invoke(_favorite);
        }
    }

    private static User? _currentUser;
    public static User? CurrentUser
    {
        get => _currentUser;
        set
        {
            if (_currentUser == value) return;
            _currentUser = value;
            UserChanged?.Invoke(_currentUser);
        }
    }

    public static event Action<string?>? FavoriteChanged;
    public static event Action<User?>? UserChanged;

    private static readonly List<string> _cultures = new();
    public static IReadOnlyList<string> Cultures => _cultures;

    public static event Action? CulturesChanged;

    public static void AddCulture(string name)
    {
        if (!_cultures.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            _cultures.Add(name);
            CulturesChanged?.Invoke();
        }
    }

    public static void RemoveCulture(string name)
    {
        if (_cultures.RemoveAll(x => x.Equals(name, StringComparison.OrdinalIgnoreCase)) > 0)
            CulturesChanged?.Invoke();
    }

    public static void ClearCultures()
    {
        _cultures.Clear();
        CulturesChanged?.Invoke();
    }
}
