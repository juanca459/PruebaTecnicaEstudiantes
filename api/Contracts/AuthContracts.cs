using System.ComponentModel.DataAnnotations;

namespace University.Api.Contracts;

public sealed record RegisterRequest(
    [property: Required, StringLength(80, MinimumLength = 2)] string FirstName,
    [property: Required, StringLength(100, MinimumLength = 2)] string LastName,
    [property: Required, EmailAddress, StringLength(180)] string Email,
    [property: Required, MinLength(12), StringLength(128)] string Password);

public sealed record LoginRequest(
    [property: Required, EmailAddress, StringLength(180)] string Email,
    [property: Required, StringLength(128)] string Password);

public sealed record UpdateStudentRequest(
    [property: Required, StringLength(80, MinimumLength = 2)] string FirstName,
    [property: Required, StringLength(100, MinimumLength = 2)] string LastName);

public sealed record StudentProfileDto(int Id, string FirstName, string LastName, string Email, DateTime CreatedAtUtc);
public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, StudentProfileDto Student);
