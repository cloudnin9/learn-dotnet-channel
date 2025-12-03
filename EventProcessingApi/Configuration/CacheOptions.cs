namespace EventProcessingApi.Configuration;

public class CacheOptions
{
    public const string SectionName = "CacheSettings";

    public string InstanceName { get; set; } = "EventProcessing:";
    public int SlidingExpirationMinutes { get; set; } = 120; // 2 hours default
}
