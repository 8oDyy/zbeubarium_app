using System.Text;
using System.Text.Json;
using MQTTnet;
using MQTTnet.Client;

namespace zbeubarium_app.Services
{
    public class Telemetry
    {
        public double? airHumidity { get; set; }
        public double? soilHumidity { get; set; }
        public double? light { get; set; }
        public double? temperature { get; set; }
    }

    public class MqttService : IAsyncDisposable
    {
        private IMqttClient? _client;
        private string _topic = "zbeubarium/telemetry";

        public event Action<Telemetry>? OnTelemetry;

        public async Task ConnectAndSubscribeAsync(
            string host, int port = 1883, string? topic = null,
            string? user = null, string? pass = null, bool cleanSession = true)
        {
            _topic = string.IsNullOrWhiteSpace(topic) ? _topic : topic;

            var factory = new MqttFactory();
            _client = factory.CreateMqttClient();

            var options = new MQTTnet.Client.Options.MqttClientOptionsBuilder()
                .WithTcpServer(host, port)
                .WithCleanSession(cleanSession)
                .WithCredentials(user ?? string.Empty, pass ?? string.Empty)
                .Build();

            _client.ApplicationMessageReceivedAsync += e =>
            {
                try
                {
                    var bytes = e.ApplicationMessage?.Payload;
                    if (bytes is { Length: > 0 })
                    {
                        var json = Encoding.UTF8.GetString(bytes);
                        var data = JsonSerializer.Deserialize<Telemetry>(json);
                        if (data != null) OnTelemetry?.Invoke(data);
                    }
                }
                catch { /* ignore */ }
                return Task.CompletedTask;
            };

            // Reco auto simple
            _client.DisconnectedAsync += async _ =>
            {
                await Task.Delay(1500);
                try { if (_client != null) await _client.ConnectAsync(options); } catch { }
                try { if (_client != null) await _client.SubscribeAsync(_topic); } catch { }
            };

            await _client.ConnectAsync(options);
            await _client.SubscribeAsync(_topic);
        }

        public async ValueTask DisposeAsync()
        {
            if (_client != null)
            {
                try { if (_client.IsConnected) await _client.DisconnectAsync(); } catch { }
                _client.Dispose();
            }
        }
    }
}
