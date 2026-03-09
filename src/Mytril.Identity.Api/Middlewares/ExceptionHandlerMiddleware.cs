using System.Net;
using System.Text.Json;
using Mytril.Identity.Api.Responses;
using Mytril.Identity.Domain.Exceptions;

namespace Mytril.Identity.Api.Middlewares;

public sealed class ExceptionHandlerMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlerMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var correlationId = context.Items[CorrelationIdMiddleware.ItemKey]?.ToString();
        var traceId = context.TraceIdentifier;

        var (statusCode, code, message) = exception switch
        {
            InvalidCredentialsException e => (HttpStatusCode.Unauthorized, e.Code, e.Message),
            TokenReuseException e => (HttpStatusCode.Unauthorized, e.Code, e.Message),
            EmailNotConfirmedException e => (HttpStatusCode.Unauthorized, e.Code, e.Message),
            UserInactiveException e => (HttpStatusCode.Unauthorized, e.Code, e.Message),
            UserBlockedException e => (HttpStatusCode.Unauthorized, e.Code, e.Message),
            NoTenantAccessException e => (HttpStatusCode.Forbidden, e.Code, e.Message),
            NoProductAccessException e => (HttpStatusCode.Forbidden, e.Code, e.Message),
            DomainValidationException e => (HttpStatusCode.BadRequest, e.Code, e.Message),
            DomainException e => (HttpStatusCode.BadRequest, e.Code, e.Message),
            _ => (HttpStatusCode.InternalServerError, "INTERNAL_SERVER_ERROR", "An unexpected error occurred.")
        };

        if (statusCode == HttpStatusCode.InternalServerError)
            logger.LogError(exception, "Unhandled error. TraceId={TraceId}", traceId);
        else
            logger.LogWarning(exception, "Request failed. Code={Code} TraceId={TraceId}", code, traceId);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var response = new ErrorResponse
        {
            Code = code,
            Message = message,
            CorrelationId = correlationId,
            TraceId = traceId
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
}

