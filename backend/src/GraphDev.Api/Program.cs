using System.Reflection;
using System.Text.Json.Serialization;
using GraphDev.Api.Middleware;
using GraphDev.Application;
using GraphDev.Domain.Entities;
using GraphDev.Domain.Enums;
using GraphDev.Infrastructure;
using GraphDev.Infrastructure.Persistence;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "GraphDev Architectural Visualizer API",
        Version = "v1",
        Description = "Automated, live-updating architectural visualizer for microservice dependencies.",
        Contact = new OpenApiContact
        {
            Name = "GraphDev Engineering Team",
            Email = "architecture@graphdev.internal"
        }
    });

    var xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFilename);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }
});

// Configure CORS for Angular Frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:4200", "https://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Application & Infrastructure Layers
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration, builder.Environment.EnvironmentName);

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "GraphDev API v1");
        c.RoutePrefix = string.Empty; // Serve Swagger at app root
    });

    // Seed sample topology in development if empty
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<GraphDevDbContext>();
    if (!db.Services.Any())
    {
        SeedDemoData(db);
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseCors("AllowAngularFrontend");
app.UseAuthorization();
app.MapControllers();

app.Run();

static void SeedDemoData(GraphDevDbContext db)
{
    var gateway = new MicroserviceNode
    {
        ServiceId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Name = "ApiGateway",
        Description = "Edge ingress router and reverse proxy",
        OwnerTeam = "PlatformSquad",
        LanguageOrFramework = "Envoy / Rust",
        Environment = EnvironmentType.Prod
    };

    var orders = new MicroserviceNode
    {
        ServiceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        Name = "OrderService",
        Description = "Core order management and checkout orchestration",
        OwnerTeam = "CheckoutSquad",
        LanguageOrFramework = ".NET 10 / C# 14",
        Environment = EnvironmentType.Prod,
        Endpoints = new List<ServiceEndpoint>
        {
            new() { EndpointId = Guid.NewGuid(), Path = "/api/v1/orders", HttpMethod = "POST", SchemaDefinition = "{\"type\":\"object\"}" },
            new() { EndpointId = Guid.NewGuid(), Path = "/api/v1/orders/{id}", HttpMethod = "GET", SchemaDefinition = "{\"type\":\"object\"}" }
        }
    };

    var payments = new MicroserviceNode
    {
        ServiceId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
        Name = "PaymentService",
        Description = "Payment gateway adapter for Stripe & PayPal",
        OwnerTeam = "BillingSquad",
        LanguageOrFramework = "Go / gRPC",
        Environment = EnvironmentType.Prod,
        Endpoints = new List<ServiceEndpoint>
        {
            new() { EndpointId = Guid.NewGuid(), Path = "/api/v1/charge", HttpMethod = "POST", SchemaDefinition = "{\"amount\":\"number\"}" }
        }
    };

    var inventory = new MicroserviceNode
    {
        ServiceId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
        Name = "InventoryService",
        Description = "Real-time SKU reservation and stock level tracking",
        OwnerTeam = "WarehouseSquad",
        LanguageOrFramework = "Java 21 / Spring Boot",
        Environment = EnvironmentType.Prod
    };

    var notifications = new MicroserviceNode
    {
        ServiceId = Guid.Parse("55555555-5555-5555-5555-555555555555"),
        Name = "NotificationService",
        Description = "Transactional email, SMS, and push dispatch",
        OwnerTeam = "CommsSquad",
        LanguageOrFramework = "Node.js / TypeScript",
        Environment = EnvironmentType.Staging
    };

    db.Services.AddRange(gateway, orders, payments, inventory, notifications);

    db.Dependencies.AddRange(
        new DependencyEdge
        {
            DependencyId = Guid.NewGuid(),
            SourceServiceId = gateway.ServiceId,
            TargetServiceId = orders.ServiceId,
            CommunicationType = CommunicationType.REST,
            Status = DependencyStatus.Active
        },
        new DependencyEdge
        {
            DependencyId = Guid.NewGuid(),
            SourceServiceId = orders.ServiceId,
            TargetServiceId = payments.ServiceId,
            CommunicationType = CommunicationType.REST,
            Status = DependencyStatus.Active
        },
        new DependencyEdge
        {
            DependencyId = Guid.NewGuid(),
            SourceServiceId = orders.ServiceId,
            TargetServiceId = inventory.ServiceId,
            CommunicationType = CommunicationType.gRPC,
            Status = DependencyStatus.Active
        },
        new DependencyEdge
        {
            DependencyId = Guid.NewGuid(),
            SourceServiceId = payments.ServiceId,
            TargetServiceId = notifications.ServiceId,
            CommunicationType = CommunicationType.Kafka,
            Status = DependencyStatus.Active
        }
    );

    db.SaveChanges();
}

public partial class Program { }
