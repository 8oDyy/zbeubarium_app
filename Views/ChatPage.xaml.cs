using System;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.Maui.Controls;
using Microsoft.Extensions.AI;                 // ← on utilise le ChatMessage du SDK
using zbeubarium_app.Services;

namespace zbeubarium_app.Views
{
    public partial class ChatPage : ContentPage
    {
        private readonly GitHubAiService _ai;

        public ObservableCollection<ChatVm> Chat { get; } = new();

        // Appelée depuis AccueilPage (Navigation.PushModalAsync)
        public ChatPage(GitHubAiService aiService)
        {
            InitializeComponent();   // nécessite x:Class identique dans le XAML
            _ai = aiService;
            BindingContext = this;

            // Message d’accueil
            Chat.Add(ChatVm.Assistant("Salut ! Je peux t’aider pour l’arrosage, l’ensoleillement ou le sol de ta culture."));
        }

        private async void OnSend(object? sender, EventArgs e)
        {
            var prompt = (PromptEntry.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(prompt)) return;

            Chat.Add(ChatVm.User(prompt));
            PromptEntry.Text = string.Empty;

            try
            {
                // ⚠️ On fabrique l’historique avec le ChatMessage DU SDK (pas ton modèle)
                var history = Chat
                    .Select(vm => new Microsoft.Extensions.AI.ChatMessage(
                        vm.IsUser ? ChatRole.User : ChatRole.Assistant,
                        vm.Text
                    ))
                    .ToList();

                var reply = await _ai.ChatAsync(prompt, history);

                Chat.Add(ChatVm.Assistant(reply));
                ScrollToBottom();
            }
            catch (Exception ex)
            {
                Chat.Add(ChatVm.Assistant($"(Erreur appel IA) {ex.Message}"));
                ScrollToBottom();
            }
        }

        private void ScrollToBottom()
        {
            if (Chat.Count == 0) return;
            var last = Chat.Last();
            ChatList.ScrollTo(last, position: ScrollToPosition.End, animate: true);
        }

        // Petit VM pour l’affichage
        public sealed class ChatVm
        {
            public bool IsUser { get; set; }
            public bool IsAssistant => !IsUser;
            public string Text { get; set; } = string.Empty;

            public static ChatVm User(string t) => new() { IsUser = true, Text = t };
            public static ChatVm Assistant(string t) => new() { IsUser = false, Text = t };
        }
    }
}