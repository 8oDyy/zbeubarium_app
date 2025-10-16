using Microsoft.Maui.Controls;

namespace zbeubarium_app.Helpers
{
    /// <summary>
    /// Helper pour gérer la navigation bottom bar commune à plusieurs pages
    /// </summary>
    public static class NavigationHelper
    {
        /// <summary>
        /// Met à jour la sélection visuelle de la bottom bar
        /// </summary>
        public static void SetSelectedTab(
            Border? tabActions, 
            Border tabAccueil, 
            Border tabCulture, 
            string route)
        {
            // Réinitialiser tous les onglets
            if (tabActions != null) tabActions.BackgroundColor = Colors.Transparent;
            tabAccueil.BackgroundColor = Colors.Transparent;
            tabCulture.BackgroundColor = Colors.Transparent;

            // Appliquer la couleur de sélection
            var selected = Color.FromArgb("#D9D3BC");
            switch (route.ToLowerInvariant())
            {
                case "actions":
                    if (tabActions != null) tabActions.BackgroundColor = selected;
                    break;
                case "culture":
                    tabCulture.BackgroundColor = selected;
                    break;
                default: // "accueil"
                    tabAccueil.BackgroundColor = selected;
                    break;
            }
        }

        /// <summary>
        /// Handler générique pour la navigation par tap
        /// </summary>
        public static async void OnNavTapped(TappedEventArgs? e, string currentRoute)
        {
            var route = e?.Parameter?.ToString();
            if (string.IsNullOrWhiteSpace(route)) return;
            if (route.Equals(currentRoute, StringComparison.OrdinalIgnoreCase)) return;
            
            await Shell.Current.GoToAsync($"//{route}");
        }
    }
}
