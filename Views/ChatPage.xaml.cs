using Microsoft.Maui.Controls;
using System;
using System.Collections.ObjectModel;
using zbeubarium_app.Models;
using zbeubarium_app.Services;
using zbeubarium_app.Helpers;

namespace zbeubarium_app.Views
{
    public partial class ChatPage : ContentPage
    {
        private readonly GitHubAiService _ai;
        public ObservableCollection<ChatVm> Chat { get; } = new();

        // === Constructeur par défaut (utilise DI via ServiceHelper) ===
        public ChatPage() : this(ServiceHelper.GetService<GitHubAiService>())
        { }

        // === Constructeur avec injection explicite ===
        public ChatPage(GitHubAiService aiService)
        {
            InitializeComponent();
            _ai = aiService;
            BindingContext = this;

            Chat.Add(ChatVm.Assistant("Salut 👋 Je peux t'aider pour tes cultures ! Pose-moi ta question."));
        }

        private async void OnSendClicked(object sender, EventArgs e)
        {
            var input = PromptEntry.Text?.Trim();
            if (string.IsNullOrWhiteSpace(input)) return;

            // Ajouter le message de l'utilisateur
            Chat.Add(ChatVm.User(input));
            PromptEntry.Text = string.Empty;
            
            // Fermer le clavier
            PromptEntry.Unfocus();
            
            // Scroller vers le bas après l'ajout du message utilisateur
            await ScrollToBottom();

            try
            {
                // ✅ Utilise le ChatMessage du namespace "zbeubarium_app.Models"
                var reply = await _ai.ChatAsync(new ChatMessage[]
                {
                    new ChatMessage { Role = "system", Text = "Tu es un assistant spécialisé en cultures (terrarium, plantes, etc.). Réponds en français." },
                    new ChatMessage { Role = "user", Text = input }
                });

                Chat.Add(ChatVm.Assistant(string.IsNullOrWhiteSpace(reply)
                    ? "Je n'ai pas réussi à obtenir une réponse."
                    : reply));
                    
                // Scroller vers le bas après la réponse de l'assistant
                await ScrollToBottom();
            }
            catch (Exception ex)
            {
                Chat.Add(ChatVm.Assistant($"❌ Erreur côté service IA : {ex.Message}"));
                await ScrollToBottom();
            }
        }

        private void OnEntryCompleted(object sender, EventArgs e) => OnSendClicked(sender, e);
        
        private async System.Threading.Tasks.Task ScrollToBottom()
        {
            try
            {
                // Attendre un peu pour que le layout soit mis à jour
                await System.Threading.Tasks.Task.Delay(100);
                
                // Scroller vers le bas
                await MessagesScrollView.ScrollToAsync(0, MessagesScrollView.ContentSize.Height, true);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ChatPage] Erreur scroll: {ex.Message}");
            }
        }

        private async void OnBackHomeClicked(object sender, EventArgs e)
        {
            try
            {
                await Navigation.PopModalAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ChatPage] Erreur fermeture modal: {ex.Message}");
            }
        }
    }
}