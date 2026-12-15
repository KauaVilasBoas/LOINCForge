using LoincForge.BuildingBlocks.Cqrs;

// Composition root. Endpoints, persistence and authentication arrive with their own issues.
var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddDispatcher(typeof(LoincForge.Application.AssemblyMarker).Assembly);

var app = builder.Build();
app.MapDefaultEndpoints();
app.Run();
