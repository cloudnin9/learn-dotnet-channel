using EventProcessingApi.Models;

namespace EventProcessingApi.Services;

/// <summary>
/// Interface for event channel operations (producer-consumer queue)
/// </summary>
public interface IEventChannel
{
    /// <summary>
    /// Attempts to write an event to the channel
    /// </summary>
    /// <param name="event">Event to write</param>
    /// <returns>True if successful, false if channel is full</returns>
    bool TryWrite(Event @event);

    /// <summary>
    /// Reads all events from the channel asynchronously
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Async enumerable of events</returns>
    IAsyncEnumerable<Event> ReadAllAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Marks the channel as complete (no more writes)
    /// </summary>
    void Complete();
}
