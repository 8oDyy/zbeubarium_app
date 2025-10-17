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
            
            // Gérer l'apparition du clavier
            PromptEntry.Focused += OnEntryFocused;
            PromptEntry.Unfocused += OnEntryUnfocused;
        }
        
        private void OnEntryFocused(object? sender, FocusEventArgs e)
        {
            // Le clavier va apparaître, on ne fait rien de spécial
            // Le système va automatiquement ajuster la vue
        }
        
        private void OnEntryUnfocused(object? sender, FocusEventArgs e)
        {
            // Le clavier va disparaître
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
            
            // Ajouter l'indicateur de chargement
            var loadingMessage = ChatVm.Loading();
            Chat.Add(loadingMessage);
            await ScrollToBottom();

            try
            {
                // ✅ Utilise le ChatMessage du namespace "zbeubarium_app.Models"
                var reply = await _ai.ChatAsync(new ChatMessage[]
                {
                    new ChatMessage { Role = "system", Text = "Tu es un assistant spécialisé en cultures (terrarium, plantes, etc.). Réponds en français de manière structurée avec des listes numérotées ou à puces quand c'est pertinent." },
                    new ChatMessage { Role = "user", Text = input }
                });

                // Retirer l'indicateur de chargement
                Chat.Remove(loadingMessage);
                
                // Formater la réponse
                var formattedReply = FormatResponse(reply);
                
                Chat.Add(ChatVm.Assistant(string.IsNullOrWhiteSpace(formattedReply)
                    ? "Je n'ai pas réussi à obtenir une réponse."
                    : formattedReply));
                    
                // Scroller vers le bas après la réponse de l'assistant
                await ScrollToBottom();
            }
            catch (Exception ex)
            {
                // Retirer l'indicateur de chargement en cas d'erreur
                Chat.Remove(loadingMessage);
                Chat.Add(ChatVm.Assistant($"❌ Erreur côté service IA : {ex.Message}"));
                await ScrollToBottom();
            }
        }
        
        private string FormatResponse(string response)
        {
            if (string.IsNullOrWhiteSpace(response)) return response;
            
            // Remplacer les patterns de formatage markdown
            var formatted = response;
            
            // Gérer les listes numérotées (ex: "1. **titre** : texte")
            formatted = System.Text.RegularExpressions.Regex.Replace(
                formatted,
                @"(\d+)\.\s*\*\*([^*]+)\*\*\s*:\s*",
                "$1. $2:\n   "
            );
            
            // Gérer les titres en gras (ex: "**titre**")
            formatted = System.Text.RegularExpressions.Regex.Replace(
                formatted,
                @"\*\*([^*]+)\*\*",
                "$1"
            );
            
            // Ajouter des sauts de ligne après les points pour une meilleure lisibilité
            formatted = System.Text.RegularExpressions.Regex.Replace(
                formatted,
                @"(\d+\.\s+[^\n]+)\n\s*(\d+\.)",
                "$1\n\n$2"
            );
            
            return formatted;
        }

        private void OnEntryCompleted(object sender, EventArgs e) => OnSendClicked(sender, e);
        
        private async System.Threading.Tasks.Task ScrollToBottom()
        {
            try
            {
                // Attendre un peu pour que le layout soit mis à jour
                await System.Threading.Tasks.Task.Delay(100);
                
                // Scroller vers le dernier message dans la CollectionView
                if (Chat.Count > 0)
                {
                    MessagesView.ScrollTo(Chat.Count - 1, position: ScrollToPosition.End, animate: true);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ChatPage] Erreur scroll: {ex.Message}");
            }
        }

        private void OnBackgroundTapped(object sender, EventArgs e)
        {
            // Fermer le clavier quand on tape en dehors de l'Entry
            PromptEntry?.Unfocus();
        }
        
        private void OnMessageTapped(object sender, EventArgs e)
        {
            // Fermer le clavier quand on tape sur un message
            PromptEntry?.Unfocus();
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