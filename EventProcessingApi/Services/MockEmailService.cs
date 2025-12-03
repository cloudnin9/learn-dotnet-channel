using EventProcessingApi.Models;

namespace EventProcessingApi.Services;

/// <summary>
/// Mock email service that logs to console instead of sending real emails
/// </summary>
public class MockEmailService : IEmailService
{
    private readonly ILogger<MockEmailService> _logger;

    public MockEmailService(ILogger<MockEmailService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Simulates sending an email by logging to console
    /// </summary>
    public Task SendEventNotificationAsync(Event @event)
    {
        _logger.LogInformation(
            "📧 [MOCK EMAIL] Event notification sent for Event ID: {EventId}, Type: {EventType}, Status: {Status}",
            @event.Id,
            @event.EventType,
            @event.Status);

        // Simulate async operation
        return Task.CompletedTask;
    }
}
