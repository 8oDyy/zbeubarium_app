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
}
