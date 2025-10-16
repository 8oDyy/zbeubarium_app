using Microsoft.Maui.Controls;
using System;
using System.Threading.Tasks;
using zbeubarium_app.Services;
using zbeubarium_app.Helpers;
using zbeubarium_app.Controllers;

namespace zbeubarium_app.Views
{
    public partial class ProfilePage : ContentPage
    {
        private readonly AzureApiService _azureService;
        private int _userId;

        public ProfilePage()
        {
            InitializeComponent();
            _azureService = ServiceHelper.GetService<AzureApiService>();
            LoadUserInfo();
        }

        private void LoadUserInfo()
        {
            _userId = int.Parse(Preferences.Get("user_id", "0"));
            var username = Preferences.Get("username", "Utilisateur");
            var email = Preferences.Get("email", "email@example.com");

            UsernameLabel.Text = username;
            EmailLabel.Text = email;
        }

        private async void OnBackClicked(object sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }

        private async void OnChangeUsernameClicked(object sender, EventArgs e)
        {
            var newUsername = await DisplayPromptAsync(
                "Modifier le nom d'utilisateur",
                "Entrez votre nouveau nom d'utilisateur :",
                initialValue: UsernameLabel.Text,
                maxLength: 50,
                keyboard: Keyboard.Text);

            if (string.IsNullOrWhiteSpace(newUsername))
                return;

            try
            {
                var success = await _azureService.UpdateUsernameAsync(_userId, newUsername);
                
                if (success)
                {
                    Preferences.Set("username", newUsername);
                    UsernameLabel.Text = newUsername;
                    await DisplayAlert("Succès", "Nom d'utilisateur modifié avec succès !", "OK");
                }
                else
                {
                    await DisplayAlert("Erreur", "Impossible de modifier le nom d'utilisateur.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Erreur", $"Une erreur est survenue : {ex.Message}", "OK");
            }
        }

        private async void OnChangeEmailClicked(object sender, EventArgs e)
        {
            var newEmail = await DisplayPromptAsync(
                "Modifier l'email",
                "Entrez votre nouvelle adresse email :",
                initialValue: EmailLabel.Text,
                maxLength: 100,
                keyboard: Keyboard.Email);

            if (string.IsNullOrWhiteSpace(newEmail))
                return;

            try
            {
                var success = await _azureService.UpdateEmailAsync(_userId, newEmail);
                
                if (success)
                {
                    Preferences.Set("email", newEmail);
                    EmailLabel.Text = newEmail;
                    await DisplayAlert("Succès", "Email modifié avec succès !", "OK");
                }
                else
                {
                    await DisplayAlert("Erreur", "Impossible de modifier l'email.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Erreur", $"Une erreur est survenue : {ex.Message}", "OK");
            }
        }

        private async void OnChangePasswordClicked(object sender, EventArgs e)
        {
            var currentPassword = await DisplayPromptAsync(
                "Modifier le mot de passe",
                "Entrez votre mot de passe actuel :",
                keyboard: Keyboard.Text);

            if (string.IsNullOrWhiteSpace(currentPassword))
                return;

            var newPassword = await DisplayPromptAsync(
                "Nouveau mot de passe",
                "Entrez votre nouveau mot de passe :",
                keyboard: Keyboard.Text);

            if (string.IsNullOrWhiteSpace(newPassword))
                return;

            var confirmPassword = await DisplayPromptAsync(
                "Confirmer le mot de passe",
                "Confirmez votre nouveau mot de passe :",
                keyboard: Keyboard.Text);

            if (newPassword != confirmPassword)
            {
                await DisplayAlert("Erreur", "Les mots de passe ne correspondent pas.", "OK");
                return;
            }

            try
            {
                var success = await _azureService.UpdatePasswordAsync(_userId, currentPassword, newPassword);
                
                if (success)
                {
                    await DisplayAlert("Succès", "Mot de passe modifié avec succès !", "OK");
                }
                else
                {
                    await DisplayAlert("Erreur", "Mot de passe actuel incorrect.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Erreur", $"Une erreur est survenue : {ex.Message}", "OK");
            }
        }

        private async void OnLogoutClicked(object sender, EventArgs e)
        {
            var confirm = await DisplayAlert(
                "Déconnexion",
                "Êtes-vous sûr de vouloir vous déconnecter ?",
                "Oui",
                "Non");

            if (!confirm)
                return;

            // Effacer les préférences
            Preferences.Clear();

            // Retourner à la page de login
            var authController = ServiceHelper.GetService<AuthController>();
            var navPage = new NavigationPage(new LoginPage(authController))
            {
                BarBackgroundColor = Colors.Transparent,
                BarTextColor = Colors.Transparent
            };
            NavigationPage.SetHasNavigationBar(navPage, false);
            Application.Current.MainPage = navPage;
        }

        private async void OnDeleteAccountClicked(object sender, EventArgs e)
        {
            var confirm = await DisplayAlert(
                "Supprimer le compte",
                "⚠️ ATTENTION : Cette action est irréversible !\n\nToutes vos données seront définitivement supprimées.\n\nÊtes-vous absolument sûr de vouloir supprimer votre compte ?",
                "Oui, supprimer",
                "Annuler");

            if (!confirm)
                return;

            // Demander confirmation avec le mot de passe
            var password = await DisplayPromptAsync(
                "Confirmation",
                "Entrez votre mot de passe pour confirmer la suppression :",
                keyboard: Keyboard.Text);

            if (string.IsNullOrWhiteSpace(password))
                return;

            try
            {
                var success = await _azureService.DeleteAccountAsync(_userId, password);
                
                if (success)
                {
                    await DisplayAlert("Compte supprimé", "Votre compte a été supprimé avec succès.", "OK");
                    
                    // Effacer les préférences
                    Preferences.Clear();
                    
                    // Retourner à la page de login
                    var authController = ServiceHelper.GetService<AuthController>();
                    var navPage = new NavigationPage(new LoginPage(authController))
                    {
                        BarBackgroundColor = Colors.Transparent,
                        BarTextColor = Colors.Transparent
                    };
                    NavigationPage.SetHasNavigationBar(navPage, false);
                    Application.Current.MainPage = navPage;
                }
                else
                {
                    await DisplayAlert("Erreur", "Mot de passe incorrect ou impossible de supprimer le compte.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Erreur", $"Une erreur est survenue : {ex.Message}", "OK");
            }
        }
    }
}
