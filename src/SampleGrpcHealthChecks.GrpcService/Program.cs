using SampleGrpcHealthChecks.GrpcService.Services;
using SampleGrpcHealthChecks.ServiceDefaults;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddGrpc();

//AddOpenTelemetry (see SampleGrpcHealthChecks.ServiceDefaults)
builder.AddServiceTelemetry();

builder.Services
	.AddGrpcHealthChecks(options => options.Services.Map("greet.Greeter", r => r.Tags.Contains("greeter")))
	.AddCheck("self", () => HealthCheckResult.Healthy(), ["live", "greeter"]);

var app = builder.Build();

// Configure the HTTP request pipeline.
app.MapGrpcService<GreeterService>();
app.MapGet("/", () => "Communication with gRPC endpoints must be made through a gRPC client. To learn how to create a client, visit: https://go.microsoft.com/fwlink/?linkid=2086909");

app.MapGrpcHealthChecksService();

await app.RunAsync().ConfigureAwait(false);
