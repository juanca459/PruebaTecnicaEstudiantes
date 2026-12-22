using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using University.Api.Services;
using University.Api.Contracts;
using University.Api.Domain;
using University.Api.Repositories;

namespace University.Api.Tests.Features;

public sealed class AuthApiTests : IClassFixture<AuthApiFactory>
{
    private readonly HttpClient _client;
    private readonly AuthApiFactory _factory;

    public AuthApiTests(AuthApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public void TestHostLoadsJwtConfiguration()
    {
        var configuration = _factory.Services.GetRequiredService<IConfiguration>();
        Assert.Equal("PruebaTecnica.Tests", configuration["Jwt:Issuer"]);
        Assert.True(configuration["Jwt:SigningKey"]?.Length >= 32);
        var options = _factory.Services.GetRequiredService<IOptions<JwtOptions>>().Value;
        Assert.True(options.SigningKey.Length >= 32);
        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<AuthService>();
        var jwt = (JwtOptions)typeof(AuthService)
            .GetField("_jwt", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(service)!;
        Assert.True(jwt.SigningKey.Length >= 32);
    }

    [Fact]
    public async Task ApiResponsesIncludeBrowserSecurityHeaders()
    {
        var response = await _client.GetAsync("/api/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal("camera=(), microphone=(), geolocation=()",
            response.Headers.GetValues("Permissions-Policy").Single());
    }

    [Fact]
    public async Task RegisterAndLoginReturnSessionWithoutExposingPassword()
    {
        var email = $"{Guid.NewGuid():N}@example.invalid";
        const string password = "ClaveSegura#2026";

        var register = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            firstName = "Ana",
            lastName = "Pérez",
            email,
            password,
        });

        Assert.True(register.StatusCode == HttpStatusCode.Created,
            await register.Content.ReadAsStringAsync());
        Assert.Equal("/api/me", register.Headers.Location?.OriginalString);
        var registered = await register.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(registered);
        Assert.False(string.IsNullOrWhiteSpace(registered.AccessToken));
        Assert.Equal(email.ToUpperInvariant(), registered.Student.Email);
        Assert.DoesNotContain(password, await register.Content.ReadAsStringAsync());

        var login = await _client.PostAsJsonAsync("/api/auth/login", new { email, password });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var authenticated = await login.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(authenticated);
        Assert.Equal(registered.Student.Id, authenticated.Student.Id);

        using var accountClient = _factory.CreateClient();
        accountClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authenticated.AccessToken);
        var ownProfile = await accountClient.GetFromJsonAsync<StudentProfileDto>("/api/me");
        Assert.NotNull(ownProfile);
        Assert.Equal(registered.Student.Id, ownProfile.Id);

        var update = await accountClient.PutAsJsonAsync("/api/me", new
        {
            firstName = "Ana María",
            lastName = "Actualizada",
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updatedProfile = await update.Content.ReadFromJsonAsync<StudentProfileDto>();
        Assert.NotNull(updatedProfile);
        Assert.Equal("Ana María", updatedProfile.FirstName);
        Assert.Equal("Actualizada", updatedProfile.LastName);

        var deleted = await accountClient.DeleteAsync("/api/me");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await accountClient.GetAsync("/api/me")).StatusCode);
    }

    [Fact]
    public async Task RegisterRejectsDuplicateEmailWithConflict()
    {
        var email = $"{Guid.NewGuid():N}@example.invalid";
        var body = new { firstName = "Ana", lastName = "Pérez", email, password = "ClaveSegura#2026" };

        var first = await _client.PostAsJsonAsync("/api/auth/register", body);
        var duplicate = await _client.PostAsJsonAsync("/api/auth/register", body);

        Assert.True(first.StatusCode == HttpStatusCode.Created,
            await first.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task RegisterRejectsShortPasswordAsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            firstName = "Ana",
            lastName = "Pérez",
            email = $"{Guid.NewGuid():N}@example.invalid",
            password = "corta",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterRejectsNameThatBecomesTooShortAfterWhitespaceNormalization()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            firstName = " A ",
            lastName = "Pérez",
            email = $"{Guid.NewGuid():N}@example.invalid",
            password = "ClaveSegura#2026",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterRejectsWhitespaceOnlyName()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            firstName = "   ",
            lastName = "Pérez",
            email = $"{Guid.NewGuid():N}@example.invalid",
            password = "ClaveSegura#2026",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task LoginRejectsUnknownAccountWithoutRevealingWhichFieldFailed()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = $"{Guid.NewGuid():N}@example.invalid",
            password = "ClaveSegura#2026",
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadAsStringAsync();
        Assert.Contains("El correo o la contraseña", problem, StringComparison.OrdinalIgnoreCase);
    }
}

public sealed class AuthApiFactory : WebApplicationFactory<Program>
{
    static AuthApiFactory()
    {
        Environment.SetEnvironmentVariable("Jwt__Issuer", "PruebaTecnica.Tests");
        Environment.SetEnvironmentVariable("Jwt__Audience", "PruebaTecnica.Tests");
        Environment.SetEnvironmentVariable("Jwt__SigningKey", "api-test-signing-key-long-enough-for-hmac-sha256");
        Environment.SetEnvironmentVariable("Jwt__LifetimeMinutes", "30");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "PruebaTecnica.Tests",
                ["Jwt:Audience"] = "PruebaTecnica.Tests",
                ["Jwt:SigningKey"] = "api-test-signing-key-long-enough-for-hmac-sha256",
                ["Jwt:LifetimeMinutes"] = "30",
                ["ConnectionStrings:University"] = "Server=localhost;Database=NotUsedByAuthenticationTests",
            }));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IStudentRepository>();
            services.AddSingleton<InMemoryStudentRepository>();
            services.AddSingleton<IStudentRepository>(provider =>
                provider.GetRequiredService<InMemoryStudentRepository>());
            services.RemoveAll<AuthService>();
            services.AddScoped<AuthService>(provider => new AuthService(
                provider.GetRequiredService<IStudentRepository>(),
                provider.GetRequiredService<IPasswordHasher<Student>>(),
                Options.Create(new JwtOptions
                {
                    Issuer = "PruebaTecnica.Tests",
                    Audience = "PruebaTecnica.Tests",
                    SigningKey = "api-test-signing-key-long-enough-for-hmac-sha256",
                    LifetimeMinutes = 30,
                })));
        });
    }
}

internal sealed class InMemoryStudentRepository : IStudentRepository
{
    private readonly ConcurrentDictionary<int, Student> _students = new();
    private int _nextId;

    public Task<Student?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        Task.FromResult(_students.Values.SingleOrDefault(student => student.Email == normalizedEmail));

    public Task<Student?> FindByIdAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(_students.GetValueOrDefault(id));

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        Task.FromResult(_students.Values.Any(student => student.Email == normalizedEmail));

    public Task AddAsync(Student student, CancellationToken cancellationToken)
    {
        student.Id = Interlocked.Increment(ref _nextId);
        _students[student.Id] = student;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public void Remove(Student student) => _students.TryRemove(student.Id, out _);
}
