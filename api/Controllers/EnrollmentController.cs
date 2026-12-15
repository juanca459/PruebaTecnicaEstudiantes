using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using University.Api.Contracts;
using University.Api.Services;

namespace University.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/me/enrollment")]
public sealed class EnrollmentController(EnrollmentService enrollment) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<EnrollmentDto>> Get(CancellationToken cancellationToken) =>
        Ok(await enrollment.GetAsync(User.RequireStudentId(), cancellationToken));

    [HttpPut]
    public async Task<ActionResult<EnrollmentDto>> Replace(ReplaceEnrollmentRequest request, CancellationToken cancellationToken) =>
        Ok(await enrollment.ReplaceAsync(User.RequireStudentId(), request.CourseIds, cancellationToken));

    [HttpDelete("{courseId:int}")]
    public async Task<ActionResult<EnrollmentDto>> Remove(int courseId, CancellationToken cancellationToken) =>
        Ok(await enrollment.RemoveCourseAsync(User.RequireStudentId(), courseId, cancellationToken));

    [HttpGet("{courseId:int}/classmates")]
    public async Task<ActionResult<IReadOnlyList<ClassmateDto>>> Classmates(int courseId, CancellationToken cancellationToken) =>
        Ok(await enrollment.GetClassmatesAsync(User.RequireStudentId(), courseId, cancellationToken));
}
