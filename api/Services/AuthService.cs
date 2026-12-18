using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using University.Api.Contracts;
using University.Api.Domain;
using University.Api.Repositories;

namespace University.Api.Services;

public sealed class AuthService(
    IStudentRepository students,
    IPasswordHasher<Student> passwordHasher,
    IOptions<JwtOptions> jwtOptions)
{
    private readonly JwtOptions _jwt = jwtOptions.Value;

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        if (await students.EmailExistsAsync(email, cancellationToken))
            throw new ConflictException("Ya existe una cuenta con ese correo.");

        var student = new Student
        {
            FirstName = NormalizeName(request.FirstName, 80, "nombre"),
            LastName = NormalizeName(request.LastName, 100, "apellido"),
            Email = email,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
        };
        student.PasswordHash = passwordHasher.HashPassword(student, request.Password);
        await students.AddAsync(student, cancellationToken);
        await students.SaveChangesAsync(cancellationToken);
        return CreateResponse(student);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var student = await students.FindByEmailAsync(NormalizeEmail(request.Email), cancellationToken);
        if (student is null) throw new UnauthorizedAccessException("El correo o la contraseña no son correctos.");

        var verification = passwordHasher.VerifyHashedPassword(student, student.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
            throw new UnauthorizedAccessException("El correo o la contraseña no son correctos.");
        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            student.PasswordHash = passwordHasher.HashPassword(student, request.Password);
            await students.SaveChangesAsync(cancellationToken);
        }
        return CreateResponse(student);
    }

    public async Task<StudentProfileDto> GetProfileAsync(int studentId, CancellationToken cancellationToken) =>
        ToProfile(await GetStudentAsync(studentId, cancellationToken));

    public async Task<StudentProfileDto> UpdateProfileAsync(int studentId, UpdateStudentRequest request, CancellationToken cancellationToken)
    {
        var student = await GetStudentAsync(studentId, cancellationToken);
        var firstName = NormalizeName(request.FirstName, 80, "nombre");
        var lastName = NormalizeName(request.LastName, 100, "apellido");
        student.FirstName = firstName;
        student.LastName = lastName;
        student.UpdatedAtUtc = DateTime.UtcNow;
        await students.SaveChangesAsync(cancellationToken);
        return ToProfile(student);
    }

    public async Task DeleteProfileAsync(int studentId, CancellationToken cancellationToken)
    {
        var student = await GetStudentAsync(studentId, cancellationToken);
        students.Remove(student);
        await students.SaveChangesAsync(cancellationToken);
    }

    private async Task<Student> GetStudentAsync(int id, CancellationToken cancellationToken) =>
        await students.FindByIdAsync(id, cancellationToken) ?? throw new NotFoundException("No se encontró la cuenta del estudiante.");

    private AuthResponse CreateResponse(Student student)
    {
        var expires = DateTime.UtcNow.AddMinutes(_jwt.LifetimeMinutes);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, student.Id.ToString()),
            new Claim(ClaimTypes.Email, student.Email),
            new Claim(ClaimTypes.Name, $"{student.FirstName} {student.LastName}"),
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.SigningKey));
        var token = new JwtSecurityToken(_jwt.Issuer, _jwt.Audience, claims,
            notBefore: DateTime.UtcNow, expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token), expires, ToProfile(student));
    }

    private static StudentProfileDto ToProfile(Student student) =>
        new(student.Id, student.FirstName, student.LastName, student.Email, student.CreatedAtUtc);

    private static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    private static string NormalizeName(string value, int maximumLength, string fieldName)
    {
        var normalized = string.Join(' ', value.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (normalized.Length is < 2 || normalized.Length > maximumLength)
            throw new ArgumentException($"El {fieldName} debe tener entre 2 y {maximumLength} caracteres.");

        return normalized;
    }
}
