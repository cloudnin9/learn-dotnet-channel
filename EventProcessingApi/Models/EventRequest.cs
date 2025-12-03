using System.ComponentModel.DataAnnotations;

namespace EventProcessingApi.Models;

/// <summary>
/// DTO for incoming event requests via the API
/// </summary>
public class EventRequest
{
    /// <summary>
    /// Type/category of the event
    /// </summary>
    [Required(ErrorMessage = "EventType is required")]
    [MaxLength(200, ErrorMessage = "EventType cannot exceed 200 characters")]
    public string EventType { get; set; } = string.Empty;

    /// <summary>
    /// Event data with Email and Mobile attributes
    /// </summary>
    [Required(ErrorMessage = "Payload is required")]
    public EventPayload Payload { get; set; } = new();
}
