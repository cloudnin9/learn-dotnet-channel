namespace EventProcessingApi.Models;

/// <summary>
/// Data Transfer Object for event status responses.
/// Returned by the GET /api/events/{id} endpoint.
/// </summary>
public record EventResponse(
    Guid Id,
    string EventType,
    string Payload,
    string Status,
    DateTime CreatedAt,
    DateTime? ProcessedAt,
    string? ErrorMessage,
    // HTTP Request Context for distributed tracing
    string? TraceId,
    string? ClientIpAddress,
    string? UserAgent,
    string? RequestPath
);
