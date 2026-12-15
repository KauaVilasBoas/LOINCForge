using LoincForge.AppHost;

var builder = DistributedApplication.CreateBuilder(args);

builder.AddLoincForgePostgres();
builder.AddLoincForgeRabbitMQ();
builder.AddLoincForgeKeycloak();

// Connection strings, the token issuer and the waits come with the issues that use them (#10).
builder
    .AddDotnetProject("api", "../LoincForge.Api/LoincForge.Api.csproj")
    // The path ServiceDefaults maps (HealthEndpointPath in LoincForge.ServiceDefaults/Extensions.cs).
    .WithHttpHealthCheck("/health");

builder.Build().Run();
