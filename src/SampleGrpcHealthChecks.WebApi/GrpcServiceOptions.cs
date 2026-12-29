namespace SampleGrpcHealthChecks.WebApi;

public record GrpcServiceOptions
{
	public Uri BaseUrl { get; set; } = default!;
}
