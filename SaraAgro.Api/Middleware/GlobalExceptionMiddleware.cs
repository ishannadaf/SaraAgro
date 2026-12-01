
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace SaraAgro.Api.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException)
            when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogDebug(
                "Request was cancelled by the client. Path: {Path}",
                context.Request.Path);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Unhandled exception. Method: {Method}, Path: {Path}",
                context.Request.Method,
                context.Request.Path);

            if (context.Response.HasStarted)
            {
                throw;
            }

            await WriteErrorResponseAsync(
                context,
                exception);
        }
    }

    private static async Task WriteErrorResponseAsync(
        HttpContext context,
        Exception exception)
    {
        var (statusCode, title, message) = exception switch
        {
            UnauthorizedAccessException =>
                (
                    HttpStatusCode.Unauthorized,
                    "Unauthorized",
                    exception.Message
                ),

            ArgumentException =>
                (
                    HttpStatusCode.BadRequest,
                    "Invalid request",
                    exception.Message
                ),

            InvalidOperationException =>
                (
                    HttpStatusCode.Conflict,
                    "Request conflict",
                    exception.Message
                ),

            KeyNotFoundException =>
                (
                    HttpStatusCode.NotFound,
                    "Resource not found",
                    exception.Message
                ),

            _ =>
                (
                    HttpStatusCode.InternalServerError,
                    "Internal server error",
                    "An unexpected error occurred. Please try again later."
                )
        };

        context.Response.Clear();
        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/problem+json";

        var problem = new ProblemDetails
        {
            Status = (int)statusCode,
            Title = title,
            Detail = message,
            Instance = context.Request.Path
        };

        problem.Extensions["traceId"] =
            context.TraceIdentifier;

        await context.Response.WriteAsJsonAsync(
            problem,
            cancellationToken: context.RequestAborted);
    }
}
