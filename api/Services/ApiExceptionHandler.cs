using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using University.Api.Features.Enrollment;

namespace University.Api.Services;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            EnrollmentRuleException => (StatusCodes.Status400BadRequest, "Solicitud inválida"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Solicitud inválida"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "No autorizado"),
            NotFoundException => (StatusCodes.Status404NotFound, "No encontrado"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflicto"),
            DbUpdateException updateException when IsUniqueViolation(updateException) =>
                (StatusCodes.Status409Conflict, "El dato ya está registrado"),
            _ => (StatusCodes.Status500InternalServerError, "Error interno")
        };

        if (status >= 500) logger.LogError(exception, "Unhandled API exception");
        else logger.LogInformation("API request rejected with {StatusCode}: {Message}", status, exception.Message);

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = status >= 500 ? "Ocurrió un error al procesar la solicitud." : exception.Message,
            Instance = context.Request.Path,
        }, cancellationToken);
        return true;
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.GetBaseException() is SqlException { Number: 2601 or 2627 };
}
