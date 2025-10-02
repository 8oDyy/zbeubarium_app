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

    public static event Action<string?>? FavoriteChanged;
}
