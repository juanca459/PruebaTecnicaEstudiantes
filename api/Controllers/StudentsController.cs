using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using University.Api.Contracts;
using University.Api.Services;

namespace University.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/students")]
public sealed class StudentsController(EnrollmentService enrollment) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<StudentRecordDto>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await enrollment.ListStudentRecordsAsync(page, pageSize, cancellationToken));
}

internal static class ClaimsPrincipalExtensions
{
    public static int RequireStudentId(this System.Security.Claims.ClaimsPrincipal user)
    {
        var value = user.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(value, out var id) && id > 0
            ? id
            : throw new UnauthorizedAccessException("La sesión no tiene un identificador de estudiante válido.");
    }
}
