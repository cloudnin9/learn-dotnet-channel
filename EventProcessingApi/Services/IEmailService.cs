using EventProcessingApi.Models;

namespace EventProcessingApi.Services;

/// <summary>
/// Interface for email notification service
/// </summary>
public interface IEmailService
{
    /// <summary>
    /// Sends an email notification for a processed event
    /// </summary>
    /// <param name="event">The event that was processed</param>
    /// <returns>Task representing the async operation</returns>
    Task SendEventNotificationAsync(Event @event);
}
