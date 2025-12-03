namespace EventProcessingApi.Models;

/// <summary>
/// Represents the processing status of an event
/// </summary>
public enum EventStatus
{
    /// <summary>
    /// Event has been received but not yet processed
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Event is currently being processed
    /// </summary>
    Processing = 1,

    /// <summary>
    /// Event processing completed successfully
    /// </summary>
    Completed = 2,

    /// <summary>
    /// Event processing failed
    /// </summary>
    Failed = 3
}
