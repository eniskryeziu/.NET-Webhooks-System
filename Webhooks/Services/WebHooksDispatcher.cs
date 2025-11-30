using System.Diagnostics;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Webhooks.Data;
using Webhooks.Models;
using Webhooks.OpenTelemetry;

namespace Webhooks.Services;
internal sealed class WebHookDispatcher(IHttpClientFactory httpClientFactory, WebhooksDbContext _context, Channel<WebhookDispatch> webhooksChannel)
{
    public async Task DispatchAsync<T>(string eventType, T data) where T : notnull
    {
        using Activity? activity = DiagnosticConfig.Source.StartActivity($"{eventType} dispatch webhook");
        activity?.AddTag("event.type", eventType);
        await webhooksChannel.Writer.WriteAsync(new WebhookDispatch(eventType, data, activity?.Id));
    }

    public async Task ProcessAsync<T>(string eventType, T data)
    {
        var subscription = await _context.WebhookSubsciptions
            .AsNoTracking()
            .Where(s => s.EventType == eventType)
            .ToListAsync();
        foreach (WebhookSubsciption webhookSubsciption in subscription)
        {
            using var httpClient = httpClientFactory.CreateClient();
            var payload = new WebhookPayload<T>
            {
                Id = Guid.NewGuid(),
                EventType = webhookSubsciption.EventType,
                SubscriptionId = webhookSubsciption.Id,
                Timestamp = DateTime.UtcNow,
                Data = data
            };

            var jsonPayload = JsonSerializer.Serialize(payload);

            try
            {
                var response = await httpClient.PostAsJsonAsync(webhookSubsciption.WebhookUrl, payload);
                var attempt = new WebhookDeliveryAttempt
                {
                    Id = Guid.NewGuid(),
                    WebhookSubscriptionId = webhookSubsciption.Id,
                    Payload = jsonPayload,
                    ResponseStatusCode = (int)response.StatusCode,
                    Success = response.IsSuccessStatusCode,
                    Timestamp = DateTime.UtcNow
                };
                _context.WebhookDeliveryAttempts.Add(attempt);
                await _context.SaveChangesAsync();
            }
            
            catch (Exception ex)
            {
                var attempt = new WebhookDeliveryAttempt
                {
                    Id = Guid.NewGuid(),
                    WebhookSubscriptionId = webhookSubsciption.Id,
                    Payload = jsonPayload,
                    ResponseStatusCode = null,
                    Success = false,
                    Timestamp = DateTime.UtcNow
                };
                _context.WebhookDeliveryAttempts.Add(attempt);
                await _context.SaveChangesAsync();

            }

        }
    }
}

