namespace zbeubarium_app.Models
{
    public sealed class ChatVm
    {
        public string Role { get; init; } = "user";        // "user" | "assistant"
        public string Text { get; init; } = string.Empty;

        // Pour le binding dans XAML
        public bool IsUser => Role == "user";
        public bool IsAssistant => Role == "assistant";

        // Fabriques pratiques
        public static ChatVm User(string text) => new() { Role = "user", Text = text };
        public static ChatVm Assistant(string text) => new() { Role = "assistant", Text = text };
    }
}