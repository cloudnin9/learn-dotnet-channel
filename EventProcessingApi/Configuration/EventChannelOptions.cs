namespace EventProcessingApi.Configuration;

/// <summary>
/// Configuration options for the event channel
/// </summary>
public class EventChannelOptions
{
    /// <summary>
    /// Maximum number of events that can be queued in the channel
    /// </summary>
    public int Capacity { get; set; } = 100;
}
