using Microsoft.EntityFrameworkCore;
using University.Api.Data;
using University.Api.Domain;

namespace University.Api.Repositories;

public sealed class StudentRepository(UniversityDbContext db) : IStudentRepository
{
    public Task<Student?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        db.Students.SingleOrDefaultAsync(student => student.Email == normalizedEmail, cancellationToken);

    public Task<Student?> FindByIdAsync(int id, CancellationToken cancellationToken) =>
        db.Students.SingleOrDefaultAsync(student => student.Id == id, cancellationToken);

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        db.Students.AnyAsync(student => student.Email == normalizedEmail, cancellationToken);

    public async Task AddAsync(Student student, CancellationToken cancellationToken) =>
        await db.Students.AddAsync(student, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    public void Remove(Student student) => db.Students.Remove(student);
}
