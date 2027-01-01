using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace SampleGrpcHealthChecks.ServiceDefaults;

/// <summary>
/// Setup shared by the gRPC service and the Web API. The health checks stay in the Program.cs of each app.
/// </summary>
public static class ServiceDefaultsExtensions
{
	/// <summary>
	/// Adds OpenTelemetry metrics and tracing with the OTLP exporter.
	/// </summary>
	public static WebApplicationBuilder AddServiceTelemetry(this WebApplicationBuilder builder)
	{
		builder.Services.AddOpenTelemetry()
			.ConfigureResource(resource => resource
			.AddService(builder.Configuration["ServiceName"]!))
			.UseOtlpExporter(OtlpExportProtocol.Grpc, new Uri(builder.Configuration["OtlpEndpointUrl"]!))
			.WithMetrics(metrics => metrics
				.AddMeter("SampleGrpcHealthChecks.")
				.AddAspNetCoreInstrumentation()
				.AddRuntimeInstrumentation()
				.AddProcessInstrumentation()
				.AddPrometheusExporter())
			.WithTracing(tracing => tracing
				.AddEntityFrameworkCoreInstrumentation()
				.AddHttpClientInstrumentation()
				.AddGrpcClientInstrumentation()
				.AddAspNetCoreInstrumentation(options => options.Filter = (httpContext) => !httpContext.Request.Path.StartsWithSegments("/swagger", StringComparison.OrdinalIgnoreCase) &&
						!httpContext.Request.Path.StartsWithSegments("/live", StringComparison.OrdinalIgnoreCase) &&
						!httpContext.Request.Path.StartsWithSegments("/healthz", StringComparison.OrdinalIgnoreCase) &&
						!httpContext.Request.Path.StartsWithSegments("/metrics", StringComparison.OrdinalIgnoreCase) &&
						!httpContext.Request.Path.StartsWithSegments("/favicon.ico", StringComparison.OrdinalIgnoreCase) &&
						!httpContext.Request.Path.Value!.Equals("/api/events/raw", StringComparison.OrdinalIgnoreCase) &&
						!httpContext.Request.Path.Value!.EndsWith(".js", StringComparison.OrdinalIgnoreCase) &&
						!httpContext.Request.Path.StartsWithSegments("/_vs", StringComparison.OrdinalIgnoreCase)));

		return builder;
	}
}
