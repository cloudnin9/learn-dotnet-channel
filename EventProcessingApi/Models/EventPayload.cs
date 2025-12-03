using System.ComponentModel.DataAnnotations;

namespace EventProcessingApi.Models;

/// <summary>
/// Strongly-typed payload for event data
/// </summary>
public class EventPayload
{
    /// <summary>
    /// Email address associated with the event
    /// </summary>
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email address format")]
    [MaxLength(255, ErrorMessage = "Email cannot exceed 255 characters")]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Mobile phone number associated with the event
    /// </summary>
    [Required(ErrorMessage = "Mobile is required")]
    [Phone(ErrorMessage = "Invalid phone number format")]
    [MaxLength(20, ErrorMessage = "Mobile cannot exceed 20 characters")]
    public string Mobile { get; set; } = string.Empty;
}
