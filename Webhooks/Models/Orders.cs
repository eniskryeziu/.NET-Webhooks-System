namespace Webhooks.Models;

public sealed record Order(Guid Id, string CustomerName, decimal Amount, DateTime CreatedAt);
public sealed record CreateOrUpdateRequest(string CustomerName, decimal Amount);
