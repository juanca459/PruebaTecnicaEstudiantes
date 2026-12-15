using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using University.Api.Contracts;
using University.Api.Services;

namespace University.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/me")]
public sealed class MeController(AuthService auth) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<StudentProfileDto>> Get(CancellationToken cancellationToken) =>
        Ok(await auth.GetProfileAsync(User.RequireStudentId(), cancellationToken));

    [HttpPut]
    public async Task<ActionResult<StudentProfileDto>> Update(UpdateStudentRequest request, CancellationToken cancellationToken) =>
        Ok(await auth.UpdateProfileAsync(User.RequireStudentId(), request, cancellationToken));

    [HttpDelete]
    public async Task<IActionResult> Delete(CancellationToken cancellationToken)
    {
        await auth.DeleteProfileAsync(User.RequireStudentId(), cancellationToken);
        return NoContent();
    }
}
