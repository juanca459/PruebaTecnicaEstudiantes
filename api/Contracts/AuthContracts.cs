using System.ComponentModel.DataAnnotations;

namespace University.Api.Contracts;

public sealed record RegisterRequest(
    [Required, StringLength(80, MinimumLength = 2)] string FirstName,
    [Required, StringLength(100, MinimumLength = 2)] string LastName,
    [Required, EmailAddress, StringLength(180)] string Email,
    [Required, MinLength(12), StringLength(128)] string Password);

public sealed record LoginRequest(
    [Required, EmailAddress, StringLength(180)] string Email,
    [Required, StringLength(128)] string Password);

public sealed record UpdateStudentRequest(
    [Required, StringLength(80, MinimumLength = 2)] string FirstName,
    [Required, StringLength(100, MinimumLength = 2)] string LastName);

public sealed record StudentProfileDto(int Id, string FirstName, string LastName, string Email, DateTime CreatedAtUtc);
public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, StudentProfileDto Student);
