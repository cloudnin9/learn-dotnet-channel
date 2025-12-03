using EventProcessingApi.Configuration;
using EventProcessingApi.Models;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace EventProcessingApi.Data;

/// <summary>
/// Caching decorator for IEventRepository implementing write-through cache pattern.
/// Wraps any IEventRepository implementation and adds distributed caching behavior.
/// Follows Open/Closed Principle: extends functionality without modifying base repository.
/// </summary>
public class CachedEventRepository : IEventRepository
{
    private readonly IEventRepository _innerRepository;
    private readonly IDistributedCache _cache;
    private readonly ILogger<CachedEventRepository> _logger;
    private readonly CacheOptions _cacheOptions;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public CachedEventRepository(
        IEventRepository innerRepository,
        IDistributedCache cache,
        ILogger<CachedEventRepository> logger,
        IOptions<CacheOptions> cacheOptions)
    {
        _innerRepository = innerRepository ?? throw new ArgumentNullException(nameof(innerRepository));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _cacheOptions = cacheOptions?.Value ?? throw new ArgumentNullException(nameof(cacheOptions));
    }

    /// <summary>
    /// Read operation: Cache-first with database fallback.
    /// </summary>
    public async Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var cacheKey = GetCacheKey(id);

        try
        {
            // 1. Try cache first
            var cachedBytes = await _cache.GetAsync(cacheKey, cancellationToken);
            if (cachedBytes != null)
            {
                _logger.LogDebug("Cache HIT for event {EventId}", id);
                return Deserialize(cachedBytes);
            }

            _logger.LogDebug("Cache MISS for event {EventId}", id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache read failed for event {EventId}, falling back to DB", id);
        }

        // 2. Cache miss - get from inner repository (database)
        var @event = await _innerRepository.GetByIdAsync(id, cancellationToken);

        // 3. Populate cache for future reads
        if (@event != null)
        {
            await SetCacheAsync(cacheKey, @event, cancellationToken);
        }

        return @event;
    }

    /// <summary>
    /// Write-through: Create in database then synchronously update cache.
    /// </summary>
    public async Task<Event> CreateAsync(Event @event, CancellationToken cancellationToken = default)
    {
        if (@event == null)
            throw new ArgumentNullException(nameof(@event));

        // 1. Write to database first (source of truth)
        var createdEvent = await _innerRepository.CreateAsync(@event, cancellationToken);

        // 2. Write to cache synchronously (write-through pattern)
        var cacheKey = GetCacheKey(createdEvent.Id);
        await SetCacheAsync(cacheKey, createdEvent, cancellationToken);

        _logger.LogDebug("Event {EventId} created with write-through caching", createdEvent.Id);

        return createdEvent;
    }

    /// <summary>
    /// Write-through: Update in database then synchronously update cache.
    /// </summary>
    public async Task UpdateAsync(Event @event, CancellationToken cancellationToken = default)
    {
        if (@event == null)
            throw new ArgumentNullException(nameof(@event));

        // 1. Update database first (source of truth)
        await _innerRepository.UpdateAsync(@event, cancellationToken);

        // 2. Update cache synchronously (write-through pattern)
        var cacheKey = GetCacheKey(@event.Id);
        await SetCacheAsync(cacheKey, @event, cancellationToken);

        _logger.LogDebug("Event {EventId} updated with write-through caching", @event.Id);
    }

    private async Task SetCacheAsync(string key, Event @event, CancellationToken cancellationToken)
    {
        try
        {
            var bytes = Serialize(@event);
            var options = new DistributedCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromMinutes(_cacheOptions.SlidingExpirationMinutes)
            };
            await _cache.SetAsync(key, bytes, options, cancellationToken);
            _logger.LogDebug("Cache updated for event {EventId} with {Minutes}min sliding expiration",
                @event.Id, _cacheOptions.SlidingExpirationMinutes);
        }
        catch (Exception ex)
        {
            // Cache write failure should NOT fail the operation (DB already updated)
            _logger.LogWarning(ex, "Cache write failed for event {EventId}, continuing with degraded performance",
                @event.Id);
        }
    }

    private static string GetCacheKey(Guid id) => $"event:{id}";

    private static byte[] Serialize(Event @event) =>
        JsonSerializer.SerializeToUtf8Bytes(@event, JsonOptions);

    private static Event? Deserialize(byte[] bytes) =>
        JsonSerializer.Deserialize<Event>(bytes, JsonOptions);
}
