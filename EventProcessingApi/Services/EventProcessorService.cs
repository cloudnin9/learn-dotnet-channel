using EventProcessingApi.Data;
using EventProcessingApi.Models;
using Microsoft.EntityFrameworkCore;

namespace EventProcessingApi.Services;

/// <summary>
/// Background service that processes events from the channel
/// Reads events, saves to database, processes them, and sends email notifications
/// </summary>
public class EventProcessorService : BackgroundService
{
    private static int _consumerIdCounter = 0;
    private readonly int _consumerId;
    private readonly IEventChannel _eventChannel;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<EventProcessorService> _logger;

    public EventProcessorService(
        IEventChannel eventChannel,
        IServiceProvider serviceProvider,
        ILogger<EventProcessorService> logger)
    {
        _eventChannel = eventChannel;
        _serviceProvider = serviceProvider;
        _logger = logger;
        _consumerId = Interlocked.Increment(ref _consumerIdCounter);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("EventProcessorService #{ConsumerId} started", _consumerId);

        try
        {            
            // Read events from channel until cancellation is requested
            await foreach (var @event in _eventChannel.ReadAllAsync(stoppingToken))
            {
                await ProcessEventAsync(@event, stoppingToken);
            }
        }
        catch (OperationCanceledException e)
        {
            // Expected exception during graceful shutdown - log and continue
            _logger.LogInformation(e, "EventProcessorService #{ConsumerId} is stopping due to cancellation", _consumerId);
        }
        catch (Exception ex)
        {
            // Fatal error - log with full context and rethrow to stop the host
            // This allows the service to restart via BackgroundServiceExceptionBehavior.StopHost
            _logger.LogCritical(ex,
                "Fatal error in EventProcessorService #{ConsumerId}. Service will stop. Exception: {ExceptionType}, Message: {Message}",
                _consumerId,
                ex.GetType().Name,
                ex.Message);
            throw; // Re-throw to stop the host and trigger service recovery
        }

        _logger.LogInformation("EventProcessorService #{ConsumerId} stopped", _consumerId);
    }

    private async Task ProcessEventAsync(Event @event, CancellationToken cancellationToken)
    {
        // Create a scope for scoped services (Repository, EmailService)
        using var scope = _serviceProvider.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IEventRepository>();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

        // Add log scopes for better traceability including HTTP request context
        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["ConsumerId"] = _consumerId,
            ["EventId"] = @event.Id,
            ["EventType"] = @event.EventType,
            ["TraceId"] = @event.TraceId ?? "N/A",
            ["ClientIpAddress"] = @event.ClientIpAddress ?? "N/A",
            ["UserAgent"] = @event.UserAgent ?? "N/A",
            ["RequestPath"] = @event.RequestPath ?? "N/A"
        }))
        {
            try
            {
                _logger.LogInformation(
                    "Consumer #{ConsumerId} processing event {EventId} of type {EventType}",
                    _consumerId,
                    @event.Id,
                    @event.EventType);

            // Step 1: Save event to database with Pending status (write-through cache)
            @event.Status = EventStatus.Pending;
            await repository.CreateAsync(@event, cancellationToken);

            _logger.LogDebug("Event {EventId} created with write-through cache", @event.Id);

            // Step 2: Update to Processing status (write-through cache)
            @event.Status = EventStatus.Processing;
            await repository.UpdateAsync(@event, cancellationToken);

            _logger.LogDebug("Event {EventId} updated to Processing status", @event.Id);

            // Step 3: Process the event (mock implementation)
            await ProcessEvent(@event, cancellationToken);

            // Step 4: Update status to Completed (write-through cache)
            @event.Status = EventStatus.Completed;
            @event.ProcessedAt = DateTime.UtcNow;
            await repository.UpdateAsync(@event, cancellationToken);

            _logger.LogDebug("Event {EventId} processing completed with write-through cache", @event.Id);

            // Step 5: Send email notification
            await emailService.SendEventNotificationAsync(@event);

            _logger.LogInformation(
                "Consumer #{ConsumerId} successfully processed event {EventId} of type {EventType}",
                _consumerId,
                @event.Id,
                @event.EventType);
        }
        catch (Exception ex)
        {
            // Log the processing error with full context
            _logger.LogError(
                ex,
                "Consumer #{ConsumerId} error processing event {EventId} of type {EventType}. Exception: {ExceptionType}, Message: {ErrorMessage}",
                _consumerId,
                @event.Id,
                @event.EventType,
                ex.GetType().Name,
                ex.Message);

            // Mark event as failed in database (write-through cache)
            try
            {
                @event.Status = EventStatus.Failed;
                @event.ProcessedAt = DateTime.UtcNow;
                @event.ErrorMessage = ex.Message;

                await repository.UpdateAsync(@event, cancellationToken);
            }
            catch (Exception saveEx)
            {
                // Error recovery failed - log and continue
                // This is intentional: we don't want to crash the service if we can't save the error state
                // The original exception has already been logged above
                _logger.LogError(
                    saveEx,
                    "Failed to save error status for event {EventId}. Exception: {ExceptionType}, Message: {Message}",
                    @event.Id,
                    saveEx.GetType().Name,
                    saveEx.Message);
                // Not rethrowing - we continue processing other events (resilient error handling pattern)
            }

            // Exception handled - continue processing other events (log and continue pattern)
            // We don't rethrow because one failed event shouldn't stop the entire processing pipeline
            }
        }
    }

    /// <summary>
    /// Mock event processing logic
    /// Replace this with actual business logic in the future
    /// </summary>
    private async Task ProcessEvent(Event @event, CancellationToken cancellationToken)
    {
        _logger.LogDebug("Processing event {EventId}...", @event.Id);

        // Simulate some processing work with a small delay
        await Task.Delay(100, cancellationToken);

        // TODO: Add actual event processing logic here
        // For now, this is just a placeholder

        _logger.LogDebug("Event {EventId} processing logic completed", @event.Id);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("EventProcessorService #{ConsumerId} is stopping gracefully", _consumerId);

        // Only mark channel as complete when the last consumer stops
        // Note: In a multi-consumer setup, each consumer will call Complete(),
        // but the channel will only complete once
        _eventChannel.Complete();

        await base.StopAsync(cancellationToken);
    }
}
