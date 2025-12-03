using EventProcessingApi.Models;

namespace EventProcessingApi.Data;

/// <summary>
/// Repository abstraction for Event data operations.
/// Enables decorator pattern for adding cross-cutting concerns (caching, logging, etc.)
/// without modifying the core business logic.
/// </summary>
public interface IEventRepository
{
    /// <summary>
    /// Retrieves an event by its unique identifier.
    /// </summary>
    Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new event in the data store.
    /// </summary>
    Task<Event> CreateAsync(Event @event, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing event in the data store.
    /// </summary>
    Task UpdateAsync(Event @event, CancellationToken cancellationToken = default);
}
