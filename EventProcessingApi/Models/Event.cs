using System.ComponentModel.DataAnnotations;

namespace EventProcessingApi.Models;

/// <summary>
/// Represents an event that is received, processed, and stored in the database
/// </summary>
public class Event
{
    /// <summary>
    /// Unique identifier for the event
    /// </summary>
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Type/category of the event
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string EventType { get; set; } = string.Empty;

    /// <summary>
    /// JSON payload containing event data
    /// </summary>
    [Required]
    public string Payload { get; set; } = string.Empty;

    /// <summary>
    /// Current processing status of the event
    /// </summary>
    public EventStatus Status { get; set; } = EventStatus.Pending;

    /// <summary>
    /// Timestamp when the event was created/received
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Timestamp when the event processing was completed
    /// </summary>
    public DateTime? ProcessedAt { get; set; }

    /// <summary>
    /// Error message if processing failed
    /// </summary>
    [MaxLength(1000)]
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// HTTP request trace identifier for correlation (W3C TraceContext)
    /// </summary>
    [MaxLength(100)]
    public string? TraceId { get; set; }

    /// <summary>
    /// Client IP address that originated the request
    /// </summary>
    [MaxLength(45)]
    public string? ClientIpAddress { get; set; }

    /// <summary>
    /// User agent string from the HTTP request
    /// </summary>
    [MaxLength(500)]
    public string? UserAgent { get; set; }

    /// <summary>
    /// Request path that was called
    /// </summary>
    [MaxLength(200)]
    public string? RequestPath { get; set; }
}
