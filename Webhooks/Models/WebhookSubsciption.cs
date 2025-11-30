namespace Webhooks.Models;

public sealed record WebhookSubsciption(Guid Id, string EventType, string WebhookUrl, DateTime CreateOnUtc);
public sealed record CreateWebhookRequest(string EventType, string WebhookUrl);