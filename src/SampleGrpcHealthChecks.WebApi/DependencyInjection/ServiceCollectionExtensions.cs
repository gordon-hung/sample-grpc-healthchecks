using SampleGrpcHealthChecks.GrpcService;
using SampleGrpcHealthChecks.WebApi;
using SampleGrpcHealthChecks.WebApi.Interceptors;
using Grpc.Core;
using Grpc.Health.V1;
using Grpc.Net.Client.Balancer;
using Grpc.Net.Client.Configuration;
using Grpc.Net.ClientFactory;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddWebApi(
		this IServiceCollection services,
		Action<GrpcServiceOptions, IServiceProvider> grpcServiceOptions)
	{
		services.AddOptions<GrpcServiceOptions>().Configure(grpcServiceOptions);

		services.TryAddSingleton<TracingHandlerInterceptor>();

		services.TryAddSingleton<LoggingHandlerInterceptor>();

		services.TryAddSingleton<ErrorHandlerInterceptor>();

		services.AddGrpcServiceClient();

		services.TryAddSingleton<ResolverFactory>(sp => new DnsResolverFactory(refreshInterval: TimeSpan.FromSeconds(30)));

		return services;
	}

	private static IServiceCollection AddGrpcServiceClient(
		this IServiceCollection services)
	{
		var grpcServiceOptions = services.BuildServiceProvider().GetRequiredService<IOptions<GrpcServiceOptions>>().Value;

		services.AddGrpcServiceClient<Greeter.GreeterClient>(grpcServiceOptions.BaseUrl);

		services.AddGrpcServiceClient<Health.HealthClient>(grpcServiceOptions.BaseUrl);

		return services;
	}

	/// <summary>
	/// Adds a typed client with the retry policy and interceptors that every client of the gRPC service uses.
	/// </summary>
	private static IHttpClientBuilder AddGrpcServiceClient<TClient>(
		this IServiceCollection services,
		Uri baseUrl)
		where TClient : class
	{
		var credentials = baseUrl.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase)
		   ? ChannelCredentials.SecureSsl
		   : ChannelCredentials.Insecure;

		return services.AddGrpcClient<TClient>(
			options =>
			{
				options.Address = baseUrl;
				options.ChannelOptionsActions.Add(options =>
				{
					options.Credentials = credentials;
					options.ServiceConfig = new ServiceConfig
					{
						MethodConfigs =   {
						new MethodConfig
						{
							Names = { MethodName.Default },
							RetryPolicy = new RetryPolicy
							{
								MaxAttempts = 5,
								InitialBackoff = TimeSpan.FromSeconds(1),
								MaxBackoff = TimeSpan.FromSeconds(5),
								BackoffMultiplier = 1.5,
								RetryableStatusCodes = { StatusCode.Unavailable }
							}
						}
						}
					};
				});
			})
			.AddInterceptor<TracingHandlerInterceptor>(InterceptorScope.Client)
			.AddInterceptor<LoggingHandlerInterceptor>(InterceptorScope.Client)
			.AddInterceptor<ErrorHandlerInterceptor>(InterceptorScope.Client);
	}
}
