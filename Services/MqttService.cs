using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;
using System.Text;

namespace zbeubarium_app.Services;

public class MqttService
{
    private IMqttClient? _mqttClient;
    private MqttClientOptions? _options;
    private readonly MqttFactory _mqttFactory;

    public event EventHandler<string>? MessageReceived;
    public event EventHandler<string>? StatusChanged;

    public bool IsConnected => _mqttClient?.IsConnected ?? false;

    public MqttService()
    {
        _mqttFactory = new MqttFactory();
    }

    public async Task ConnectAsync(string broker, int port, string? username = null, string? password = null)
    {
        try
        {
            _mqttClient = _mqttFactory.CreateMqttClient();

            var optionsBuilder = new MqttClientOptionsBuilder()
                .WithTcpServer(broker, port)
                .WithCleanSession();

            if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
            {
                optionsBuilder.WithCredentials(username, password);
            }

            _options = optionsBuilder.Build();

            _mqttClient.ApplicationMessageReceivedAsync += OnMessageReceivedAsync;
            _mqttClient.DisconnectedAsync += OnDisconnectedAsync;

            var result = await _mqttClient.ConnectAsync(_options);

            if (result.ResultCode == MqttClientConnectResultCode.Success)
            {
                StatusChanged?.Invoke(this, "Connecté au broker MQTT");
            }
            else
            {
                StatusChanged?.Invoke(this, $"Échec de connexion: {result.ResultCode}");
            }
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke(this, $"Erreur: {ex.Message}");
        }
    }

    public async Task DisconnectAsync()
    {
        if (_mqttClient != null && _mqttClient.IsConnected)
        {
            await _mqttClient.DisconnectAsync();
            StatusChanged?.Invoke(this, "Déconnecté du broker MQTT");
        }
    }

    public async Task SubscribeAsync(string topic)
    {
        if (_mqttClient == null || !_mqttClient.IsConnected)
        {
            StatusChanged?.Invoke(this, "Non connecté au broker");
            return;
        }

        try
        {
            var subscribeOptions = _mqttFactory.CreateSubscribeOptionsBuilder()
                .WithTopicFilter(f => f.WithTopic(topic).WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce))
                .Build();

            await _mqttClient.SubscribeAsync(subscribeOptions);
            StatusChanged?.Invoke(this, $"Abonné au topic: {topic}");
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke(this, $"Erreur d'abonnement: {ex.Message}");
        }
    }

    public async Task UnsubscribeAsync(string topic)
    {
        if (_mqttClient == null || !_mqttClient.IsConnected)
        {
            StatusChanged?.Invoke(this, "Non connecté au broker");
            return;
        }

        try
        {
            var unsubscribeOptions = _mqttFactory.CreateUnsubscribeOptionsBuilder()
                .WithTopicFilter(topic)
                .Build();

            await _mqttClient.UnsubscribeAsync(unsubscribeOptions);
            StatusChanged?.Invoke(this, $"Désabonné du topic: {topic}");
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke(this, $"Erreur de désabonnement: {ex.Message}");
        }
    }

    public async Task PublishAsync(string topic, string payload)
    {
        if (_mqttClient == null || !_mqttClient.IsConnected)
        {
            StatusChanged?.Invoke(this, "Non connecté au broker");
            return;
        }

        try
        {
            var message = new MqttApplicationMessageBuilder()
                .WithTopic(topic)
                .WithPayload(payload)
                .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                .WithRetainFlag(false)
                .Build();

            await _mqttClient.PublishAsync(message);
            StatusChanged?.Invoke(this, $"Message publié sur {topic}: {payload}");
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke(this, $"Erreur de publication: {ex.Message}");
        }
    }

    private Task OnMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs e)
    {
        var payload = Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment);
        var message = $"[{e.ApplicationMessage.Topic}] {payload}";
        MessageReceived?.Invoke(this, message);
        return Task.CompletedTask;
    }

    private Task OnDisconnectedAsync(MqttClientDisconnectedEventArgs e)
    {
        StatusChanged?.Invoke(this, "Déconnecté du broker");
        return Task.CompletedTask;
    }
}
