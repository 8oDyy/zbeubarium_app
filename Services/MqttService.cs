using System.Text;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;

namespace zbeubarium_app.Services
{
    // plus "sealed", plus de singleton static
    public class MqttService
    {
        private readonly MqttFactory _factory;
        private IMqttClient? _client;

        private string? _host; private int _port; private string? _user; private string? _pass;

        public event EventHandler<string>? MessageReceived;
        public event EventHandler<string>? StatusChanged;

        public bool IsConnected => _client?.IsConnected ?? false;

        // ✅ constructeur PUBLIC sans paramètres (ok pour DI)
        public MqttService()
        {
            _factory = new MqttFactory();
        }

        public async Task EnsureConnectedAsync(string host, int port, string? user, string? pass)
        {
            var need = !IsConnected || _host != host || _port != port || _user != user || _pass != pass;
            if (!need) return;

            _host = host; _port = port; _user = user; _pass = pass;
            await ConnectAsync(host, port, user, pass);
        }

        public async Task ConnectAsync(string host, int port, string? user, string? pass)
        {
            try
            {
                _client?.Dispose();
                _client = _factory.CreateMqttClient();

                var builder = new MqttClientOptionsBuilder()
                    .WithTcpServer(host, port)
                    .WithClientId($"zbeubarium-{Environment.MachineName}")
                    .WithCleanSession(true);

                if (!string.IsNullOrEmpty(user) && !string.IsNullOrEmpty(pass))
                    builder.WithCredentials(user, pass);

                var options = builder.Build();

                _client.ApplicationMessageReceivedAsync += OnMsg;
                _client.DisconnectedAsync += OnDisc;

                var res = await _client.ConnectAsync(options);
                StatusChanged?.Invoke(this, res.ResultCode == MqttClientConnectResultCode.Success
                    ? $"✅ Connecté à {host}:{port}"
                    : $"❌ Connexion échouée: {res.ResultCode}");
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"Erreur connex.: {ex.Message}");
            }
        }

        public async Task SubscribeAsync(string topic)
        {
            if (_client is null || !_client.IsConnected)
            {
                StatusChanged?.Invoke(this, "Non connecté au broker");
                return;
            }

            try
            {
                var sub = _factory.CreateSubscribeOptionsBuilder()
                    .WithTopicFilter(f => f.WithTopic(topic).WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce))
                    .Build();

                await _client.SubscribeAsync(sub);
                StatusChanged?.Invoke(this, $"📡 Sub: {topic}");
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"Erreur sub: {ex.Message}");
            }
        }

        public async Task PublishAsync(string topic, string payload, bool retain = false)
        {
            if (_client is null || !_client.IsConnected)
            {
                StatusChanged?.Invoke(this, "Non connecté au broker");
                return;
            }

            try
            {
                var msg = new MqttApplicationMessageBuilder()
                    .WithTopic(topic)
                    .WithPayload(payload)
                    .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                    .WithRetainFlag(retain)
                    .Build();

                await _client.PublishAsync(msg);
                StatusChanged?.Invoke(this, $"📤 {topic} <= {payload}");
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"Erreur pub: {ex.Message}");
            }
        }

        private Task OnMsg(MqttApplicationMessageReceivedEventArgs e)
        {
            var payload = Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment);
            MessageReceived?.Invoke(this, $"[{e.ApplicationMessage.Topic}] {payload}");
            return Task.CompletedTask;
        }

        private Task OnDisc(MqttClientDisconnectedEventArgs e)
        {
            StatusChanged?.Invoke(this, "Déconnecté du broker");
            return Task.CompletedTask;
        }
    }

    // (optionnel) à sortir un jour de ce fichier
    public static class Secrets
    {
        public const string MqttHost = "20.199.83.120";
        public const int MqttPort = 1883;
        public const string MqttUser = "terrarium";
        public const string MqttPass = "samy";
    }
}