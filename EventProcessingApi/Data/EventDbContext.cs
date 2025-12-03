using EventProcessingApi.Models;
using Microsoft.EntityFrameworkCore;

namespace EventProcessingApi.Data;

/// <summary>
/// Database context for event processing
/// </summary>
public class EventDbContext : DbContext
{
    public EventDbContext(DbContextOptions<EventDbContext> options) : base(options)
    {
    }

    /// <summary>
    /// Events table
    /// </summary>
    public DbSet<Event> Events { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.EventType)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.Payload)
                .IsRequired();

            entity.Property(e => e.Status)
                .IsRequired()
                .HasConversion<string>(); // Store enum as string in database

            entity.Property(e => e.CreatedAt)
                .IsRequired();

            entity.Property(e => e.ProcessedAt)
                .IsRequired(false);

            entity.Property(e => e.ErrorMessage)
                .HasMaxLength(1000)
                .IsRequired(false);

            // Add index on CreatedAt for faster queries
            entity.HasIndex(e => e.CreatedAt);

            // Add index on Status for filtering
            entity.HasIndex(e => e.Status);
        });
    }
}
