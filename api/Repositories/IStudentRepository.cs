using University.Api.Domain;

namespace University.Api.Repositories;

public interface IStudentRepository
{
    Task<Student?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<Student?> FindByIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task AddAsync(Student student, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
    void Remove(Student student);
}
