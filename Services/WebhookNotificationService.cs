using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace FleetManager.Services
{
    /// <summary>
    /// Envoie un événement JSON vers une URL (webhook) si configuré.
    /// </summary>
    public class WebhookNotificationService
    {
        private readonly IConfiguration _configuration;
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

        public WebhookNotificationService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendAsync(string eventType, object payload)
        {
            var url = _configuration["Webhooks:Url"];
            if (string.IsNullOrWhiteSpace(url))
                return;

            try
            {
                var body = JsonSerializer.Serialize(new { eventType, at = DateTime.UtcNow, payload });
                using var content = new StringContent(body, Encoding.UTF8, "application/json");
                await Http.PostAsync(url, content);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"WebhookNotificationService: {ex.Message}");
            }
        }
    }
}
