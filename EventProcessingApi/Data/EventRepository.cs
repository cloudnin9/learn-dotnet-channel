using EventProcessingApi.Models;
using Microsoft.EntityFrameworkCore;

namespace EventProcessingApi.Data;

/// <summary>
/// Base repository implementation using Entity Framework Core.
/// Handles direct database operations without caching logic (Single Responsibility Principle).
/// </summary>
public class EventRepository : IEventRepository
{
    private readonly EventDbContext _dbContext;
    private readonly ILogger<EventRepository> _logger;

    public EventRepository(EventDbContext dbContext, ILogger<EventRepository> logger)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Querying database for event {EventId}", id);

        return await _dbContext.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<Event> CreateAsync(Event @event, CancellationToken cancellationToken = default)
    {
        if (@event == null)
            throw new ArgumentNullException(nameof(@event));

        _logger.LogDebug("Creating event {EventId} in database", @event.Id);

        _dbContext.Events.Add(@event);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return @event;
    }

    public async Task UpdateAsync(Event @event, CancellationToken cancellationToken = default)
    {
        if (@event == null)
            throw new ArgumentNullException(nameof(@event));

        _logger.LogDebug("Updating event {EventId} in database", @event.Id);

        _dbContext.Events.Update(@event);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
