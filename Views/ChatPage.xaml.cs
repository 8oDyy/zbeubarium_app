using Microsoft.Maui.Controls;
using System;
using System.Collections.ObjectModel;
using System.Net.Http;
using zbeubarium_app.Models;
using zbeubarium_app.Services;

namespace zbeubarium_app.Views
{
    public partial class ChatPage : ContentPage
    {
        private readonly GitHubAiService _ai;
        public ObservableCollection<ChatVm> Chat { get; } = new();

        // === Constructeur par défaut (fallback DI) ===
        public ChatPage() : this(
            DependencyService.Get<GitHubAiService>() ?? new GitHubAiService(new HttpClient(), null))
        { }

        // === Constructeur avec injection explicite ===
        public ChatPage(GitHubAiService aiService)
        {
            InitializeComponent();
            _ai = aiService;
            BindingContext = this;

            Chat.Add(ChatVm.Assistant("Salut 👋 Je peux t’aider pour tes cultures ! Pose-moi ta question."));
        }

        private async void OnSendClicked(object sender, EventArgs e)
        {
            var input = PromptEntry.Text?.Trim();
            if (string.IsNullOrWhiteSpace(input)) return;

            Chat.Add(ChatVm.User(input));
            PromptEntry.Text = string.Empty;

            try
            {
                // ✅ Utilise le ChatMessage du namespace "zbeubarium_app.Services"
                var reply = await _ai.ChatAsync(new zbeubarium_app.Services.ChatMessage[]
                {
                    new zbeubarium_app.Services.ChatMessage
                    {
                        Role = "system",
                        Text = "Tu es un assistant spécialisé en cultures (terrarium, plantes, etc.). Réponds en français."
                    },
                    new zbeubarium_app.Services.ChatMessage
                    {
                        Role = "user",
                        Text = input
                    }
                });

                Chat.Add(ChatVm.Assistant(string.IsNullOrWhiteSpace(reply)
                    ? "Je n’ai pas réussi à obtenir une réponse."
                    : reply));
            }
            catch (Exception ex)
            {
                Chat.Add(ChatVm.Assistant($"❌ Erreur côté service IA : {ex.Message}"));
            }
        }

        private void OnEntryCompleted(object sender, EventArgs e) => OnSendClicked(sender, e);

        private async void OnBackHomeClicked(object sender, EventArgs e)
            => await Shell.Current.GoToAsync("//AccueilPage");

        private async void OnHistoryClicked(object sender, EventArgs e)
            => await DisplayAlert("Historique", "Fonctionnalité à venir 🔜", "OK");
    }
}