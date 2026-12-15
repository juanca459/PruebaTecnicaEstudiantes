using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using University.Api.Contracts;
using University.Api.Services;

namespace University.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/courses")]
public sealed class CoursesController(CourseService courses) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<CourseListDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CourseListDto>> List(CancellationToken cancellationToken) =>
        Ok(await courses.ListAsync(cancellationToken));
}
