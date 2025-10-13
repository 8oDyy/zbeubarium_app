using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using zbeubarium_app.Models;
using zbeubarium_app.Services;

namespace zbeubarium_app.Views
{
    public partial class ChatPage : ContentPage
    {
        private readonly GitHubAiService _ai;

        // Fichier d'historique
        private static readonly string HistoryPath =
            Path.Combine(FileSystem.AppDataDirectory, "zbeubarium", "chat.json");

        private static readonly JsonSerializerOptions _jsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        public ObservableCollection<ChatVm> Chat { get; } = new();

        // --- typing indicator ---
        private CancellationTokenSource? _typingCts;
        private ChatVm? _typingMsg;

        // ✅ Constructeur unique (service optionnel)
        public ChatPage(GitHubAiService? ai = null)
        {
            InitializeComponent();

            _ai = ai
                 ?? DependencyService.Get<GitHubAiService>()
                 ?? new GitHubAiService(new HttpClient(), null);

            BindingContext = this;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadHistoryAsync();
            if (Chat.Count == 0)
                Chat.Add(ChatVm.Assistant("Salut ! Comment puis-je t’aider avec ton terrarium ? 🪴"));
        }

        // Navigation Accueil
        private async void OnBackHomeClicked(object sender, EventArgs e)
        {
            try { await Shell.Current.GoToAsync("//accueil"); }
            catch { await Navigation.PopModalAsync(); }
        }

        // Entrée -> envoyer
        private void OnEntryCompleted(object? sender, EventArgs e)
            => OnSendClicked(sender, e);

        // === Envoi ===
        private async void OnSendClicked(object? sender, EventArgs e)
        {
            var text = PromptEntry.Text?.Trim();
            if (string.IsNullOrEmpty(text)) return;

            Chat.Add(ChatVm.User(text));
            PromptEntry.Text = string.Empty;
            ScrollToEnd();

            // Affiche "..."
            StartTypingIndicator();

            string rawAnswer;
            try
            {
                rawAnswer = await _ai.ChatAsync(text);
            }
            catch
            {
                rawAnswer = "Désolé, le service IA est indisponible pour le moment.";
            }

            // Retire "..."
            StopTypingIndicator();

            // Nettoyage Markdown -> joli texte à puces et titres
            var pretty = PrettyMarkdown(rawAnswer);

            Chat.Add(ChatVm.Assistant(pretty));
            ScrollToEnd();
            await SaveHistoryAsync();
        }

        private void ScrollToEnd()
        {
            if (Chat.Count > 0)
                MessagesView.ScrollTo(Chat.Last(), position: ScrollToPosition.End, animate: true);
        }

        // === Historique ===
        private async Task SaveHistoryAsync()
        {
            try
            {
                var json = JsonSerializer.Serialize(Chat.Select(c => new ChatMessage
                {
                    Role = c.Role,
                    Text = c.Text
                }), _jsonOpts);

                var dir = Path.GetDirectoryName(HistoryPath)!;
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                await File.WriteAllTextAsync(HistoryPath, json);
            }
            catch { /* silencieux */ }
        }

        private async Task LoadHistoryAsync()
        {
            try
            {
                if (!File.Exists(HistoryPath)) return;

                var json = await File.ReadAllTextAsync(HistoryPath);
                var msgs = JsonSerializer.Deserialize<ChatMessage[]>(json, _jsonOpts) ?? Array.Empty<ChatMessage>();

                Chat.Clear();
                foreach (var m in msgs)
                    Chat.Add(new ChatVm(m.Role, m.Text));

                ScrollToEnd();
            }
            catch { /* silencieux */ }
        }

        private async Task ClearHistoryAsync()
        {
            try
            {
                if (File.Exists(HistoryPath))
                    File.Delete(HistoryPath);
            }
            catch { /* ignore */ }

            Chat.Clear();
            Chat.Add(ChatVm.Assistant("Historique effacé. Pose-moi une question !"));
            ScrollToEnd();
        }

        // === Menu Historique ===
        private async void OnHistoryClicked(object? sender, EventArgs e)
        {
            var choice = await DisplayActionSheet("Historique", "Fermer", null,
                "Recharger", "Vider");

            switch (choice)
            {
                case "Recharger":
                    await LoadHistoryAsync();
                    break;
                case "Vider":
                    await ClearHistoryAsync();
                    break;
            }
        }

        // --- Typing indicator ("...") ---
        private void StartTypingIndicator()
        {
            StopTypingIndicator();

            _typingMsg = ChatVm.Assistant("…");
            Chat.Add(_typingMsg);
            ScrollToEnd();

            _typingCts = new CancellationTokenSource();
            var token = _typingCts.Token;

            _ = Task.Run(async () =>
            {
                var frames = new[] { "·", "··", "···" };
                int i = 0;
                while (!token.IsCancellationRequested)
                {
                    var txt = frames[i++ % frames.Length];
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        if (_typingMsg != null) _typingMsg.Text = txt;
                    });
                    try { await Task.Delay(350, token); } catch { }
                }
            }, token);
        }

        private void StopTypingIndicator()
        {
            try { _typingCts?.Cancel(); } catch { }
            _typingCts?.Dispose();
            _typingCts = null;

            if (_typingMsg != null && Chat.Contains(_typingMsg))
                Chat.Remove(_typingMsg);

            _typingMsg = null;
        }

        // --- Nettoyage léger Markdown -> texte lisible dans Label ---
        private static string PrettyMarkdown(string md)
        {
            if (string.IsNullOrWhiteSpace(md)) return string.Empty;

            md = md.Replace("\r", "");
            var lines = md.Split('\n');

            var sb = new StringBuilder();
            foreach (var raw in lines)
            {
                var line = raw.TrimEnd();

                // Titres
                if (line.StartsWith("### "))
                {
                    sb.AppendLine("— " + RemoveBold(line[4..]));
                    continue;
                }
                if (line.StartsWith("## "))
                {
                    sb.AppendLine(RemoveBold(line[3..]).ToUpperInvariant());
                    continue;
                }
                if (line.StartsWith("# "))
                {
                    sb.AppendLine(RemoveBold(line[2..]).ToUpperInvariant());
                    continue;
                }

                // Puces
                if (line.StartsWith("- "))
                {
                    sb.AppendLine("• " + RemoveBold(line[2..]));
                    continue;
                }
                if (line.StartsWith("* "))
                {
                    sb.AppendLine("• " + RemoveBold(line[2..]));
                    continue;
                }

                // Lignes vides
                if (string.IsNullOrWhiteSpace(line))
                {
                    sb.AppendLine();
                    continue;
                }

                // texte normal
                sb.AppendLine(RemoveBold(line));
            }

            // compactage léger
            var result = Regex.Replace(sb.ToString(), @"\n{3,}", "\n\n").TrimEnd();
            return result;

            static string RemoveBold(string s)
                => Regex.Replace(s, @"\*\*(.+?)\*\*", "$1");
        }
    }

    // ViewModel léger pour l’affichage + INotify pour "..."
    public sealed class ChatVm : BindableObject
    {
        private string _text;
        public string Role { get; }
        public string Text { get => _text; set { _text = value; OnPropertyChanged(); } }
        public bool IsUser => Role == "user";
        public bool IsAssistant => Role == "assistant";

        public ChatVm(string role, string text)
        {
            Role = role;
            _text = text;
        }

        public static ChatVm User(string t) => new("user", t);
        public static ChatVm Assistant(string t) => new("assistant", t);
    }
}