using University.Api.Domain;

namespace University.Api.Repositories;

public interface ICourseRepository
{
    Task<IReadOnlyList<Course>> ListAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<Course>> FindByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken);
}
