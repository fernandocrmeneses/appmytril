namespace Mytril.Identity.Api.Responses;

public sealed class ErrorResponse
{
    public string Code { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string? CorrelationId { get; init; }
    public string? TraceId { get; init; }
}

