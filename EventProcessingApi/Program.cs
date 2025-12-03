using EventProcessingApi.Configuration;
using EventProcessingApi.Data;
using EventProcessingApi.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container

// Configure options using IOptions pattern
builder.Services.Configure<EventChannelOptions>(
    builder.Configuration.GetSection("ChannelOptions"));
builder.Services.Configure<ProcessingOptions>(
    builder.Configuration.GetSection("ProcessingOptions"));

// Database configuration
builder.Services.AddDbContext<EventDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Configure cache options
builder.Services.Configure<CacheOptions>(
    builder.Configuration.GetSection(CacheOptions.SectionName));

// Redis distributed cache configuration
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("RedisConnection");
    options.InstanceName = builder.Configuration["CacheSettings:InstanceName"];
});

// Repository pattern with decorator (SOLID Open/Closed Principle)
// 1. Register base repository (without caching)
builder.Services.AddScoped<EventRepository>();

// 2. Register IEventRepository with caching decorator
builder.Services.AddScoped<IEventRepository>(serviceProvider =>
{
    // Get base repository
    var baseRepository = serviceProvider.GetRequiredService<EventRepository>();

    // Get dependencies for decorator
    var cache = serviceProvider.GetRequiredService<Microsoft.Extensions.Caching.Distributed.IDistributedCache>();
    var logger = serviceProvider.GetRequiredService<ILogger<CachedEventRepository>>();
    var cacheOptions = serviceProvider.GetRequiredService<IOptions<CacheOptions>>();

    // Wrap base repository with caching decorator
    return new CachedEventRepository(baseRepository, cache, logger, cacheOptions);
});

// Channel configuration - Singleton for thread-safe access
builder.Services.AddSingleton<IEventChannel, EventChannel>();

// Email service - Scoped for use with DbContext
builder.Services.AddScoped<IEmailService, MockEmailService>();

// Background service for event processing - register multiple instances for scaling
builder.Services.Configure<HostOptions>(options =>
        {
            options.ServicesStartConcurrently = true; //<--- new .NET 8 feature
            options.ServicesStopConcurrently = true; //<--- new .NET 8 feature
        });

// Register multiple consumer instances using strongly-typed configuration
var processingOptions = builder.Configuration
    .GetSection("ProcessingOptions")
    .Get<ProcessingOptions>() ?? new ProcessingOptions();

for (int i = 0; i < processingOptions.ConsumerCount; i++)
{
    builder.Services.AddSingleton<IHostedService, EventProcessorService>();
}

// Add controllers
builder.Services.AddControllers();

// Add API documentation (Swagger/OpenAPI)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add JSON structured logging
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();
builder.Logging.AddDebug();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Event Processing API v1");
        options.RoutePrefix = string.Empty; // Serve Swagger UI at root
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

// Automatically create and migrate database on startup
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<EventDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        logger.LogInformation("Ensuring database is created and up to date...");
        await dbContext.Database.MigrateAsync();
        logger.LogInformation("Database is ready");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while migrating the database");
    }
}

// Log startup information using strongly-typed configuration
var logger2 = app.Services.GetRequiredService<ILogger<Program>>();
var channelOptions = app.Services.GetRequiredService<IOptions<EventChannelOptions>>();
logger2.LogInformation("Event Processing API started successfully - Database: {ConnectionString}",
    builder.Configuration.GetConnectionString("DefaultConnection"));
logger2.LogInformation("Processing configuration - Channel capacity: {Capacity}, Consumer instances: {ConsumerCount}",
    channelOptions.Value.Capacity, processingOptions.ConsumerCount);
try
{
    await app.RunAsync();
}
catch (Exception ex)
{
    logger2.LogCritical(ex, "Application terminated unexpectedly");
}
