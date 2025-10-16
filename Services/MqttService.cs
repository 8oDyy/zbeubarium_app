using System.Linq;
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
            System.Diagnostics.Debug.WriteLine($"[MQTT] EnsureConnectedAsync: host={host}, port={port}, user={user}");
            var need = !IsConnected || _host != host || _port != port || _user != user || _pass != pass;
            if (!need)
            {
                System.Diagnostics.Debug.WriteLine("[MQTT] Déjà connecté avec les mêmes paramètres");
                return;
            }

            _host = host; _port = port; _user = user; _pass = pass;
            await ConnectAsync(host, port, user, pass);
        }

        public async Task ConnectAsync(string host, int port, string? user, string? pass)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[MQTT] Tentative de connexion à {host}:{port}...");
                _client?.Dispose();
                _client = _factory.CreateMqttClient();

                var clientId = $"zbeubarium-{Environment.MachineName}";
                System.Diagnostics.Debug.WriteLine($"[MQTT] ClientId: {clientId}");

                var builder = new MqttClientOptionsBuilder()
                    .WithTcpServer(host, port)
                    .WithClientId(clientId)
                    .WithCleanSession(true);

                if (!string.IsNullOrEmpty(user) && !string.IsNullOrEmpty(pass))
                {
                    System.Diagnostics.Debug.WriteLine($"[MQTT] Utilisation des credentials: {user}");
                    builder.WithCredentials(user, pass);
                }

                var options = builder.Build();

                _client.ApplicationMessageReceivedAsync += OnMsg;
                _client.DisconnectedAsync += OnDisc;

                System.Diagnostics.Debug.WriteLine("[MQTT] Connexion en cours...");
                var res = await _client.ConnectAsync(options);
                
                var statusMsg = res.ResultCode == MqttClientConnectResultCode.Success
                    ? $"✅ Connecté à {host}:{port}"
                    : $"❌ Connexion échouée: {res.ResultCode}";
                
                System.Diagnostics.Debug.WriteLine($"[MQTT] {statusMsg}");
                StatusChanged?.Invoke(this, statusMsg);
            }
            catch (Exception ex)
            {
                var errorMsg = $"Erreur connex.: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"[MQTT] ❌ {errorMsg}");
                System.Diagnostics.Debug.WriteLine($"[MQTT] StackTrace: {ex.StackTrace}");
                StatusChanged?.Invoke(this, errorMsg);
            }
        }

        public async Task SubscribeAsync(string topic)
        {
            if (_client is null || !_client.IsConnected)
            {
                var msg = "Non connecté au broker";
                System.Diagnostics.Debug.WriteLine($"[MQTT] ⚠️ {msg}");
                StatusChanged?.Invoke(this, msg);
                return;
            }

            try
            {
                System.Diagnostics.Debug.WriteLine($"[MQTT] Souscription au topic: {topic}");
                var sub = _factory.CreateSubscribeOptionsBuilder()
                    .WithTopicFilter(f => f.WithTopic(topic).WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce))
                    .Build();

                var result = await _client.SubscribeAsync(sub);
                var firstItem = result.Items.FirstOrDefault();
                var resultCode = firstItem?.ResultCode.ToString() ?? "Unknown";
                System.Diagnostics.Debug.WriteLine($"[MQTT] ✅ Souscrit à: {topic} (Raison: {resultCode})");
                StatusChanged?.Invoke(this, $"📡 Sub: {topic}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MQTT] ❌ Erreur sub {topic}: {ex.Message}");
                StatusChanged?.Invoke(this, $"Erreur sub: {ex.Message}");
            }
        }

        public async Task PublishAsync(string topic, string payload, bool retain = false)
        {
            System.Diagnostics.Debug.WriteLine($"[MQTT] PublishAsync appelé: topic={topic}, payload={payload}");
            
            if (_client is null || !_client.IsConnected)
            {
                var msg = "Non connecté au broker";
                System.Diagnostics.Debug.WriteLine($"[MQTT] ⚠️ {msg}");
                StatusChanged?.Invoke(this, msg);
                return;
            }

            try
            {
                System.Diagnostics.Debug.WriteLine($"[MQTT] Publication sur {topic}...");
                var msg = new MqttApplicationMessageBuilder()
                    .WithTopic(topic)
                    .WithPayload(payload)
                    .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                    .WithRetainFlag(retain)
                    .Build();

                var result = await _client.PublishAsync(msg);
                System.Diagnostics.Debug.WriteLine($"[MQTT] ✅ Publié sur {topic}: {payload} (Raison: {result.ReasonCode})");
                StatusChanged?.Invoke(this, $"📤 {topic} <= {payload}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MQTT] ❌ Erreur pub {topic}: {ex.Message}");
                StatusChanged?.Invoke(this, $"Erreur pub: {ex.Message}");
            }
        }

        private Task OnMsg(MqttApplicationMessageReceivedEventArgs e)
        {
            var payload = Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment);
            var msg = $"[{e.ApplicationMessage.Topic}] {payload}";
            System.Diagnostics.Debug.WriteLine($"[MQTT] 📩 Message reçu: {msg}");
            MessageReceived?.Invoke(this, msg);
            return Task.CompletedTask;
        }

        private Task OnDisc(MqttClientDisconnectedEventArgs e)
        {
            var reason = e.Reason.ToString();
            System.Diagnostics.Debug.WriteLine($"[MQTT] 🔌 Déconnecté du broker. Raison: {reason}");
            if (e.Exception != null)
            {
                System.Diagnostics.Debug.WriteLine($"[MQTT] Exception: {e.Exception.Message}");
            }
            StatusChanged?.Invoke(this, "Déconnecté du broker");
            return Task.CompletedTask;
        }
    }
}