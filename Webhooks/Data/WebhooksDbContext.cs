using Microsoft.EntityFrameworkCore;
using Webhooks.Models;

namespace Webhooks.Data
{
    internal sealed class WebhooksDbContext(DbContextOptions<WebhooksDbContext> options) : DbContext(options)
    {
        public DbSet<Order> Orders { get; set; }
        public DbSet<WebhookSubsciption> WebhookSubsciptions { get; set; }
        public DbSet<WebhookDeliveryAttempt> WebhookDeliveryAttempts { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            
            modelBuilder.Entity<Order>(builder =>
            {
                builder.ToTable("orders");
                builder.HasKey(o => o.Id);
            });

            modelBuilder.Entity<WebhookSubsciption>(builder =>
            {
                builder.ToTable("subsciptions", "webhooks");
                builder.HasKey(s => s.Id);
            });

            modelBuilder.Entity<WebhookDeliveryAttempt>(builder =>
            {
                builder.ToTable("delivery_attempts", "webhooks");
                builder.HasKey(s => s.Id);
                builder.HasOne<WebhookSubsciption>()
                    .WithMany()
                    .HasForeignKey(d => d.WebhookSubscriptionId);
            });

        }
    }
}
