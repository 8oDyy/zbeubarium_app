namespace zbeubarium_app.Models
{
    public sealed class ChatMessage
    {
        public string Role { get; set; } = "user";  // "user" | "assistant" | "system"
        public string Text { get; set; } = string.Empty;

        public ChatMessage() { }

        public ChatMessage(string role, string text)
        {
            Role = role;
            Text = text;
        }

        // Méthodes statiques d’aide pour créer les messages facilement
        public static ChatMessage User(string text) => new("user", text);
        public static ChatMessage Assistant(string text) => new("assistant", text);
        public static ChatMessage System(string text) => new("system", text);
    }
}