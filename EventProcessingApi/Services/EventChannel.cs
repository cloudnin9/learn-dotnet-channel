using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EventProcessingApi.Configuration;
using EventProcessingApi.Models;
using Microsoft.Extensions.Options;

namespace EventProcessingApi.Services;

/// <summary>
/// Implementation of event channel using System.Threading.Channels
/// Provides a bounded, thread-safe queue for producer-consumer pattern
/// </summary>
public class EventChannel : IEventChannel
{
    private readonly Channel<Event> _channel;
    private readonly ILogger<EventChannel> _logger;

    public EventChannel(IOptions<EventChannelOptions> options, ILogger<EventChannel> logger)
    {
        _logger = logger;

        // Read capacity from strongly-typed configuration
        var capacity = options.Value.Capacity;

        _logger.LogInformation("Initializing EventChannel with capacity: {Capacity}", capacity);

        // Create bounded channel with Wait mode for backpressure
        var channelOptions = new BoundedChannelOptions(capacity)
        {
            // Wait when full - provides backpressure to producers
            FullMode = BoundedChannelFullMode.Wait,

            // Multiple producers (concurrent API requests)
            SingleWriter = false,

            // Multiple consumers (supports scaling with multiple background services)
            SingleReader = false
        };

        _channel = Channel.CreateBounded<Event>(channelOptions);
    }

    /// <summary>
    /// Attempts to write an event to the channel without blocking
    /// </summary>
    public bool TryWrite(Event @event)
    {
        var result = _channel.Writer.TryWrite(@event);

        if (!result)
        {
            _logger.LogWarning(
                "Failed to write event {EventId} to channel - channel is full",
                @event.Id);
        }

        return result;
    }

    /// <summary>
    /// Reads all events from the channel asynchronously
    /// </summary>
    public async IAsyncEnumerable<Event> ReadAllAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var @event in _channel.Reader.ReadAllAsync(cancellationToken))
        {
            yield return @event;
        }
    }

    /// <summary>
    /// Marks the channel as complete (no more writes allowed)
    /// </summary>
    public void Complete()
    {
        _channel.Writer.Complete();
        _logger.LogInformation("EventChannel marked as complete");
    }
}
