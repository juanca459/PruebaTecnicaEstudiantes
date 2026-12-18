using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using University.Api.Contracts;
using University.Api.Domain;
using University.Api.Repositories;
using University.Api.Services;

namespace University.Api.Tests.Features;

public sealed class AuthServiceTests
{
    [Fact]
    public async Task RegisterNormalizesIdentityAndStoresOnlyPasswordHash()
    {
        var repository = new InMemoryStudentRepository();
        var hasher = new PasswordHasher<Student>();
        var service = CreateService(repository, hasher);

        var response = await service.RegisterAsync(
            new RegisterRequest("  Ana   María ", " López ", " ana@example.invalid ", "ClaveSegura#2026"),
            CancellationToken.None);

        var stored = Assert.Single(repository.Students);
        Assert.Equal("Ana María", stored.FirstName);
        Assert.Equal("López", stored.LastName);
        Assert.Equal("ANA@EXAMPLE.INVALID", stored.Email);
        Assert.NotEqual("ClaveSegura#2026", stored.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success,
            hasher.VerifyHashedPassword(stored, stored.PasswordHash, "ClaveSegura#2026"));
        Assert.Equal(stored.Id, response.Student.Id);
        Assert.False(string.IsNullOrWhiteSpace(response.AccessToken));
    }

    [Fact]
    public async Task RegisterRejectsExistingEmailIgnoringCase()
    {
        var repository = new InMemoryStudentRepository();
        var service = CreateService(repository, new PasswordHasher<Student>());
        await service.RegisterAsync(
            new RegisterRequest("Ana", "López", "ana@example.invalid", "ClaveSegura#2026"),
            CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() => service.RegisterAsync(
            new RegisterRequest("Otra", "Persona", " ANA@example.invalid ", "OtraClave#2026"),
            CancellationToken.None));
    }

    [Fact]
    public async Task UpdateRejectsNameThatBecomesTooShortAfterWhitespaceNormalization()
    {
        var repository = new InMemoryStudentRepository();
        var service = CreateService(repository, new PasswordHasher<Student>());
        var registered = await service.RegisterAsync(
            new RegisterRequest("Ana", "López", "ana@example.invalid", "ClaveSegura#2026"),
            CancellationToken.None);

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateProfileAsync(
            registered.Student.Id,
            new UpdateStudentRequest(" A ", "López"),
            CancellationToken.None));

        Assert.Equal("Ana", Assert.Single(repository.Students).FirstName);
    }

    [Fact]
    public async Task LoginRejectsInvalidPasswordWithGenericMessage()
    {
        var repository = new InMemoryStudentRepository();
        var service = CreateService(repository, new PasswordHasher<Student>());
        await service.RegisterAsync(
            new RegisterRequest("Ana", "López", "ana@example.invalid", "ClaveSegura#2026"),
            CancellationToken.None);

        var error = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(
            new LoginRequest("ana@example.invalid", "NoEsLaClave"), CancellationToken.None));

        Assert.Equal("El correo o la contraseña no son correctos.", error.Message);
    }

    private static AuthService CreateService(IStudentRepository repository, IPasswordHasher<Student> hasher) =>
        new(repository, hasher, Options.Create(new JwtOptions
        {
            Issuer = "PruebaTecnica.Tests",
            Audience = "PruebaTecnica.Tests",
            SigningKey = "test-key-that-is-long-enough-for-hmac-sha256-2026",
            LifetimeMinutes = 30,
        }));

    private sealed class InMemoryStudentRepository : IStudentRepository
    {
        public List<Student> Students { get; } = [];

        public Task<Student?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
            Task.FromResult(Students.SingleOrDefault(student => student.Email == normalizedEmail));

        public Task<Student?> FindByIdAsync(int id, CancellationToken cancellationToken) =>
            Task.FromResult(Students.SingleOrDefault(student => student.Id == id));

        public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken) =>
            Task.FromResult(Students.Any(student => student.Email == normalizedEmail));

        public Task AddAsync(Student student, CancellationToken cancellationToken)
        {
            student.Id = Students.Count + 1;
            Students.Add(student);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public void Remove(Student student) => Students.Remove(student);
    }
}
