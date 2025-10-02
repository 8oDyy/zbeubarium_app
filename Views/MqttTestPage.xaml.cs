using zbeubarium_app.Services;

namespace zbeubarium_app.Views;

public partial class MqttTestPage : ContentPage
{
    private readonly MqttService _mqttService;

    public MqttTestPage(MqttService mqttService)
    {
        InitializeComponent();
        _mqttService = mqttService;

        // S'abonner aux événements
        _mqttService.MessageReceived += OnMqttMessageReceived;
        _mqttService.StatusChanged += OnMqttStatusChanged;
    }

    private async void OnConnectClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(BrokerEntry.Text))
        {
            await DisplayAlert("Erreur", "Veuillez entrer l'adresse du broker", "OK");
            return;
        }

        if (!int.TryParse(PortEntry.Text, out int port))
        {
            await DisplayAlert("Erreur", "Port invalide", "OK");
            return;
        }

        ConnectButton.IsEnabled = false;
        
        await _mqttService.ConnectAsync(
            BrokerEntry.Text,
            port,
            UsernameEntry.Text,
            PasswordEntry.Text
        );

        if (_mqttService.IsConnected)
        {
            DisconnectButton.IsEnabled = true;
        }
        else
        {
            ConnectButton.IsEnabled = true;
        }
    }

    private async void OnDisconnectClicked(object sender, EventArgs e)
    {
        await _mqttService.DisconnectAsync();
        ConnectButton.IsEnabled = true;
        DisconnectButton.IsEnabled = false;
    }

    private async void OnSubscribeClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SubscribeTopicEntry.Text))
        {
            await DisplayAlert("Erreur", "Veuillez entrer un topic", "OK");
            return;
        }

        await _mqttService.SubscribeAsync(SubscribeTopicEntry.Text);
    }

    private async void OnUnsubscribeClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SubscribeTopicEntry.Text))
        {
            await DisplayAlert("Erreur", "Veuillez entrer un topic", "OK");
            return;
        }

        await _mqttService.UnsubscribeAsync(SubscribeTopicEntry.Text);
    }

    private async void OnPublishClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(PublishTopicEntry.Text))
        {
            await DisplayAlert("Erreur", "Veuillez entrer un topic", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(MessageEntry.Text))
        {
            await DisplayAlert("Erreur", "Veuillez entrer un message", "OK");
            return;
        }

        await _mqttService.PublishAsync(PublishTopicEntry.Text, MessageEntry.Text);
        MessageEntry.Text = string.Empty;
    }

    private void OnClearMessagesClicked(object sender, EventArgs e)
    {
        MessagesEditor.Text = string.Empty;
    }

    private void OnMqttMessageReceived(object? sender, string message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            MessagesEditor.Text += $"{DateTime.Now:HH:mm:ss} - {message}\n";
        });
    }

    private void OnMqttStatusChanged(object? sender, string status)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StatusLabel.Text = $"{DateTime.Now:HH:mm:ss} - {status}";
        });
    }
}
