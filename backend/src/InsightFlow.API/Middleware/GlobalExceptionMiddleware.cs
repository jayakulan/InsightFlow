using System.Net;
using System.Text.Json;
using FluentValidation;
using InsightFlow.Application.Common.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace InsightFlow.API.Middleware;

public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger)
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
        var (statusCode, title, detail, errors) = exception switch
        {
            AppException appEx => (
                appEx.StatusCode,
                appEx.GetType().Name.Replace("Exception", string.Empty),
                appEx.Message,
                (IDictionary<string, string[]>?)null),
            ValidationException valEx => (
                StatusCodes.Status400BadRequest,
                "ValidationFailed",
                "One or more validation errors occurred.",
                valEx.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),
            _ => (
                (int)HttpStatusCode.InternalServerError,
                "InternalServerError",
                "An unexpected error occurred. Please try again later.",
                null)
        };

        if (statusCode >= 500)
        {
            logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
                context.Request.Method, context.Request.Path);
        }
        else
        {
            logger.LogWarning("Handled {StatusCode} exception: {Message}", statusCode, exception.Message);
        }

        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = statusCode;

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };

        if (errors is not null)
        {
            problem.Extensions["errors"] = errors;
        }

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
