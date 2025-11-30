using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Webhooks.Data;
using Webhooks.Models;
using Webhooks.OpenTelemetry;
using Webhooks.Services;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddHttpClient();
builder.Services.AddScoped<WebHookDispatcher>();
builder.Services.AddDbContext<WebhooksDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("webhooks")));

builder.Services.AddHostedService<WebhookProcessor>();
builder.Services.AddSingleton(_ => {
    return Channel.CreateBounded<WebhookDispatch>(new BoundedChannelOptions(100)
    {
        FullMode = BoundedChannelFullMode.Wait
    });
});

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(DiagnosticConfig.Source.Name));

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.MapPost("webhooks/subscriptions", async (CreateWebhookRequest request, WebhooksDbContext _context) => 
{
    var subsciption = new WebhookSubsciption(Guid.NewGuid(), request.EventType, request.WebhookUrl, DateTime.UtcNow);
    _context.WebhookSubsciptions.Add(subsciption);
    await _context.SaveChangesAsync();
    return Results.Ok(subsciption);
});


app.MapPost("/orders", async 
    (CreateOrUpdateRequest request,
    WebhooksDbContext _context,
    WebHookDispatcher webHooksDispatcher) =>
{
    var order = new Order(Guid.NewGuid(), request.CustomerName, request.Amount, DateTime.UtcNow);
    _context.Orders.Add(order);
    await _context.SaveChangesAsync();
    await webHooksDispatcher.DispatchAsync("order.created", order);
    return Results.Ok(order);
}).WithTags("Orders");

app.MapGet("/orders", async (WebhooksDbContext _context) =>
{
    return Results.Ok(await _context.Orders.ToListAsync());
}).WithTags("Orders");

app.UseAuthorization();

app.MapControllers();

app.Run();
