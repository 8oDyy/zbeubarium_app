using System.Collections.ObjectModel;
using Microsoft.Maui.Controls;

namespace zbeubarium_app.Views;

public class ChatMessage
{
    public string Text { get; set; } = "";
    public string Role { get; set; } = "user"; // "user" | "assistant"
    public bool IsUser => Role == "user";
    public bool IsAssistant => Role == "assistant";
}

public partial class InfoPage : ContentPage
{
    public ObservableCollection<ChatMessage> ChatMessages { get; } = new();

    public InfoPage()
    {
        InitializeComponent();
        Shell.SetTabBarIsVisible(this, false);
        Shell.SetNavBarIsVisible(this, true);
        NavigationPage.SetHasNavigationBar(this, true);

        BindingContext = this;

        ChatMessages.Add(new ChatMessage
        {
            Role = "assistant",
            Text = "Salut ! Pose une question (arrosage, soleil, sol, température…)."
        });
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    private void OnSendClicked(object? sender, EventArgs e)
    {
        // 🔎 Récupère les contrôles par leur x:Name pour éviter la dépendance
        // aux champs générés par le compilateur XAML
        var entry = this.FindByName<Entry>("ChatEntry");
        var list = this.FindByName<CollectionView>("ChatList");

        var text = entry?.Text?.Trim();
        if (string.IsNullOrWhiteSpace(text)) return;

        ChatMessages.Add(new ChatMessage { Role = "user", Text = text });
        ChatMessages.Add(new ChatMessage { Role = "assistant", Text = GenerateLocalAdvice(text) });

        if (entry is not null) entry.Text = string.Empty;
        if (list is not null) list.ScrollTo(ChatMessages.Count - 1, position: ScrollToPosition.End, animate: true);
    }

    private string GenerateLocalAdvice(string input)
    {
        var q = input.ToLowerInvariant();

        if (q.Contains("arros") || q.Contains("eau"))
            return "Arrosage : sol humide, pas détrempé. Arrose quand la surface est sèche au toucher.";

        if (q.Contains("soleil") || q.Contains("lumi") || q.Contains("ensoleil"))
            return "Ensoleillement : plein soleil 4–6h/j, mi-ombre s’il fait très chaud.";

        if (q.Contains("sol") || q.Contains("terre") || q.Contains("substrat"))
            return "Sol : léger et drainant (terreau + un peu de sable). Compost mature utile.";

        if (q.Contains("temp") || q.Contains("chaleur") || q.Contains("froid"))
            return "Température : idéal 15–22 °C. Évite les courants d’air froid.";

        if (q.Contains("sem") || q.Contains("germ") || q.Contains("plant"))
            return "Semis : profondeur ≈ 2–3× la taille de la graine, tasser léger, brumiser.";

        if (q.Contains("engrais") || q.Contains("fertil"))
            return "Engrais : léger et régulier (organique équilibré). Stopper si brûlures/jaunissement.";

        if (q.Contains("malad") || q.Contains("mildi") || q.Contains("puceron"))
            return "Surveillance : aérer, limiter l’excès d’eau. Pucerons : douche tiède + savon noir dilué.";

        return "Conseil général : drainage, lumière adaptée, arrosage modéré. Donne un mot-clé (arrosage, soleil, sol, température…).";
    }
}
