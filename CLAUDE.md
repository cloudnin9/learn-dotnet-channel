# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

This is a .NET 9.0 event processing API that demonstrates:
- **Producer-Consumer Pattern** using System.Threading.Channels
- **Background Service** workers with concurrent processing
- **Distributed Caching** with Redis (write-through cache pattern)
- **Repository Pattern** with decorator pattern for caching
- **PostgreSQL** database with Entity Framework Core
- **Dependency Injection** with IOptions pattern for configuration

## Common Commands

### Build and Run
```bash
# Build solution
dotnet build

# Run the API (from EventProcessingApi directory)
cd EventProcessingApi
dotnet run

# Run with hot reload
dotnet watch run
```

### Database Management
```bash
# Start infrastructure (PostgreSQL, Redis, SonarQube)
cd EventProcessingApi
docker-compose up -d

# Stop infrastructure
docker-compose down

# Alternative: Use the shell script
./start-db.sh

# Database is automatically created/migrated on application startup
# See Program.cs lines 106-121
```

### Testing the API
```bash
# The API serves Swagger UI at the root (/) in development mode
# Open http://localhost:5000 or https://localhost:5001

# Use the EventProcessingApi.http file for sample requests
# Requires VS Code REST Client extension or similar
```

## Architecture Overview

### Event Processing Flow
1. **API Endpoint** (EventsController) receives events via POST /api/events
2. **Event Channel** (bounded queue) accepts events using non-blocking TryWrite()
3. **Background Workers** (EventProcessorService) consume events from the channel
4. **Processing Pipeline** for each event:
   - Save to database with Pending status
   - Update to Processing status
   - Execute business logic (currently mock)
   - Update to Completed status
   - Send email notification (currently mock)
   - On error: Mark as Failed with error message

### Channel Configuration
- **Capacity**: Configurable bounded queue (default 200 events)
- **Consumer Count**: Multiple background worker instances (default 5)
- **Backpressure**: Returns 429 Too Many Requests when channel is full
- **Concurrency**: Multiple producers (API requests) and multiple consumers (workers)
- Configuration via appsettings.json: `ChannelOptions:Capacity` and `ProcessingOptions:ConsumerCount`

### Caching Strategy (Write-Through Pattern)
The **CachedEventRepository** wraps the base **EventRepository** using the Decorator Pattern:
- **Read Path**: Cache-first, database fallback, then populate cache
- **Write Path**: Database first (source of truth), then synchronous cache update
- **Cache Failures**: Gracefully degraded (logged but not thrown)
- Redis distributed cache with sliding expiration (default 120 minutes)
- Configuration via appsettings.json: `CacheSettings:SlidingExpirationMinutes`

### Dependency Registration Pattern
The caching decorator is registered in Program.cs (lines 32-49) using:
1. Base repository registered as `EventRepository`
2. Decorator registered as `IEventRepository` wrapping the base
3. This follows SOLID Open/Closed Principle - extends functionality without modification

### Background Service Scaling
- Multiple EventProcessorService instances registered in a loop (Program.cs lines 64-72)
- Each consumer has a unique ID for traceability in logs
- .NET 8+ feature: `ServicesStartConcurrently` and `ServicesStopConcurrently` enabled
- Graceful shutdown: Channel marked complete, all in-flight events processed

### Configuration Management
Uses strongly-typed configuration via IOptions pattern:
- **EventChannelOptions**: Channel capacity
- **ProcessingOptions**: Consumer count
- **CacheOptions**: Cache expiration settings
- All configured in appsettings.json with strongly-typed classes in Configuration folder

### Error Handling Philosophy
- **Controller**: Validation errors return 400, channel full returns 429
- **Background Service**: Log and continue for individual event failures (resilient pattern)
- **Fatal Errors**: Rethrow to stop host and trigger service recovery
- **Cache Failures**: Always degrade gracefully, never fail operations

## Key Design Patterns

1. **Repository Pattern**: Abstraction over data access (IEventRepository)
2. **Decorator Pattern**: CachedEventRepository wraps EventRepository
3. **Producer-Consumer**: System.Threading.Channels for async event queue
4. **Options Pattern**: Strongly-typed configuration with IOptions<T>
5. **Background Service**: EventProcessorService as IHostedService
6. **Dependency Injection**: All services registered in Program.cs

## Database Connections

Default connection strings in appsettings.json:
- **PostgreSQL**: `Host=localhost;Port=5432;Database=eventprocessing;Username=postgres;Password=postgres`
- **Redis**: `localhost:6379`

Override in appsettings.Development.json or environment variables for different environments.

## Logging

Structured JSON logging configured for production-ready observability:
- JSON formatted console output (single-line, UTC timestamps)
- Log scopes used in EventProcessorService for event context
- Correlation via ConsumerId and EventId in logs
- Default log levels in appsettings.json

## Project Structure

- **Controllers/**: API endpoints (EventsController)
- **Services/**: Business logic (EventChannel, EventProcessorService, IEmailService)
- **Data/**: Repository implementations (EventRepository, CachedEventRepository, EventDbContext)
- **Models/**: Domain entities (Event, EventStatus, EventRequest, EventResponse)
- **Configuration/**: Strongly-typed configuration classes
- **Program.cs**: Service registration and middleware pipeline

## Important Implementation Notes

- The database is automatically created on startup via `EnsureCreatedAsync()` (Program.cs line 114)
- Events are **not** persisted to database until consumed by background workers
- The channel provides **in-memory** buffering between API and database
- Cache decorator is transparent - consuming code uses IEventRepository without knowing about caching
- Multiple consumers can scale event processing horizontally
