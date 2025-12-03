using System.Text.Json;
using EventProcessingApi.Data;
using EventProcessingApi.Models;
using EventProcessingApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventProcessingApi.Controllers;

/// <summary>
/// API Controller for receiving and queuing events
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class EventsController : ControllerBase
{
    private readonly IEventChannel _eventChannel;
    private readonly IEventRepository _repository;
    private readonly ILogger<EventsController> _logger;

    public EventsController(
        IEventChannel eventChannel,
        IEventRepository repository,
        ILogger<EventsController> logger)
    {
        _eventChannel = eventChannel;
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// Receives a new event and queues it for processing
    /// </summary>
    /// <param name="request">Event request containing type and payload</param>
    /// <returns>202 Accepted with event ID if successful, 429 if channel is full, 400 for validation errors</returns>
    /// <response code="202">Event accepted and queued for processing</response>
    /// <response code="400">Invalid request data</response>
    /// <response code="429">Too many requests - system is overloaded</response>
    [HttpPost]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public IActionResult CreateEvent([FromBody] EventRequest request)
    {
        // Model validation is automatic via [ApiController]
        if (!ModelState.IsValid)
        {
            _logger.LogWarning("Invalid event request received");
            return BadRequest(ModelState);
        }

        // Create event entity with HTTP request context
        var @event = new Event
        {
            Id = Guid.NewGuid(),
            EventType = request.EventType,
            Payload = JsonSerializer.Serialize(request.Payload),
            Status = EventStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            // Capture HTTP request context for distributed tracing
            TraceId = HttpContext.TraceIdentifier,
            ClientIpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = HttpContext.Request.Headers.UserAgent.ToString(),
            RequestPath = HttpContext.Request.Path.ToString()
        };

        // Try to write to channel (non-blocking)
        var success = _eventChannel.TryWrite(@event);

        if (!success)
        {
            _logger.LogWarning(
                "Failed to queue event {EventId} - channel is full (backpressure)",
                @event.Id);

            return StatusCode(
                StatusCodes.Status429TooManyRequests,
                new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Too Many Requests",
                    Detail = "The system is currently overloaded. Please try again later.",
                    Instance = HttpContext.Request.Path
                });
        }

        _logger.LogInformation(
            "Event {EventId} of type {EventType} queued for processing",
            @event.Id,
            @event.EventType);

        // Return 202 Accepted with event ID
        return AcceptedAtAction(
            actionName: nameof(GetEventStatus),
            routeValues: new { id = @event.Id },
            value: new CreateEventResponse
            {
                EventId = @event.Id,
                Message = "Event accepted and queued for processing",
                QueuedAt = @event.CreatedAt
            });
    }

    /// <summary>
    /// Gets the status of an event by ID (with distributed caching)
    /// </summary>
    /// <param name="id">Event ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Event status information or 404 if not found</returns>
    /// <response code="200">Event found and status returned</response>
    /// <response code="404">Event not found</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventResponse>> GetEventStatus(
        Guid id,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Retrieving status for event {EventId}", id);

        // Repository handles cache-first lookup automatically (via decorator)
        var @event = await _repository.GetByIdAsync(id, cancellationToken);

        if (@event == null)
        {
            _logger.LogWarning("Event {EventId} not found", id);
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Event Not Found",
                Detail = $"Event with ID {id} was not found.",
                Instance = HttpContext.Request.Path
            });
        }

        _logger.LogDebug("Event {EventId} found with status {Status}", id, @event.Status);

        return Ok(MapToResponse(@event));
    }

    /// <summary>
    /// Maps domain Event entity to EventResponse DTO
    /// </summary>
    private static EventResponse MapToResponse(Event @event) => new(
        @event.Id,
        @event.EventType,
        @event.Payload,
        @event.Status.ToString(),
        @event.CreatedAt,
        @event.ProcessedAt,
        @event.ErrorMessage,
        @event.TraceId,
        @event.ClientIpAddress,
        @event.UserAgent,
        @event.RequestPath
    );
}

/// <summary>
/// Response model for event creation
/// </summary>
public class CreateEventResponse
{
    /// <summary>
    /// Unique identifier for the event
    /// </summary>
    public Guid EventId { get; set; }

    /// <summary>
    /// Message about the event status
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Timestamp when the event was queued
    /// </summary>
    public DateTime QueuedAt { get; set; }
}
