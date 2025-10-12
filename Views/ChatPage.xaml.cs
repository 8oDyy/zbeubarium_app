using System;
using System.Text.Json;
using Microsoft.Maui.Controls;
using zbeubarium_app.Services;

namespace zbeubarium_app.Views
{
    public partial class ChatPage : ContentPage
    {
        private readonly GitHubAiService _ai;

        // Références trouvées dynamiquement dans le XAML
        private Entry _promptEntry = null!;
        private Label? _outputLabel;        // optionnel si tu utilises MarkdownView
        private object? _outputMd;          // MarkdownView (CommunityToolkit) si présent

        public ChatPage(GitHubAiService ai)
        {
            InitializeComponent();
            _ai = ai;

            // Récupère les contrôles par leur x:Name (selon ton XAML actuel)
            _promptEntry = this.FindByName<Entry>("PromptEntry")!;
            _outputLabel = this.FindByName<Label>("OutputLabel");   // peut être null si tu as remplacé par MarkdownView
            _outputMd = this.FindByName<object>("OutputMd");     // MarkdownView du Toolkit (si présent)
        }

        private async void OnSendClicked(object sender, EventArgs e)
        {
            var text = _promptEntry.Text?.Trim();
            if (string.IsNullOrEmpty(text))
                return;

            try
            {
                SetOutput("⏳ Réflexion en cours…");

                // Appel IA (peut déjà renvoyer du Markdown si tu as mis à jour GitHubAiService)
                var res = await _ai.ChatAsync(text);

                // Sécurise : si jamais c'est encore le JSON brut, on extrait choices[0].message.content
                var content = ExtractAssistantContent(res);

                // Affiche (MarkdownView si dispo, sinon Label)
                SetOutput(content);

                _promptEntry.Text = string.Empty;
            }
            catch (Exception ex)
            {
                SetOutput($"**Erreur IA :** `{ex.Message}`");
            }
        }

        /// <summary>
        /// Si la chaîne ressemble à une réponse JSON de /chat/completions,
        /// on extrait choices[0].message.content. Sinon on renvoie tel quel.
        /// </summary>
        private static string ExtractAssistantContent(string raw)
        {
            try
            {
                // Heuristique simple pour éviter de parser inutilement
                if (string.IsNullOrWhiteSpace(raw) || raw.Length < 2 || raw[0] != '{')
                    return raw;

                using var doc = JsonDocument.Parse(raw);
                var root = doc.RootElement;

                if (!root.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
                    return raw;

                var content = choices[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();

                return content ?? raw;
            }
            catch
            {
                // En cas d’échec du parse, on affiche la chaîne telle quelle
                return raw;
            }
        }

        /// <summary>
        /// Affiche prioritairement dans un MarkdownView nommé "OutputMd" (Toolkit).
        /// À défaut, tombe sur le Label "OutputLabel".
        /// </summary>
        private void SetOutput(string markdownOrText)
        {
            // 1) Si un MarkdownView (CommunityToolkit) nommé OutputMd est présent, on l’utilise.
            if (_outputMd is not null)
            {
                // Réflexion légère pour ne pas dépendre du type exact du Toolkit
                var prop = _outputMd.GetType().GetProperty("Markdown");
                if (prop is not null && prop.CanWrite)
                {
                    prop.SetValue(_outputMd, markdownOrText);
                    return;
                }
            }

            // 2) Sinon, fallback sur le Label classique
            if (_outputLabel is not null)
            {
                _outputLabel.Text = markdownOrText;
                return;
            }

            // 3) Si rien n’existe (cas extrême), on ne fait rien.
        }
    }
}