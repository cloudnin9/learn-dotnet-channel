namespace EventProcessingApi.Configuration;

/// <summary>
/// Configuration options for event processing
/// </summary>
public class ProcessingOptions
{
    /// <summary>
    /// Number of concurrent consumer instances to process events
    /// </summary>
    public int ConsumerCount { get; set; } = 3;
}
