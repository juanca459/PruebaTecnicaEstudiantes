using Microsoft.EntityFrameworkCore;
using University.Api.Data;
using University.Api.Domain;

namespace University.Api.Repositories;

public sealed class CourseRepository(UniversityDbContext db) : ICourseRepository
{
    public async Task<IReadOnlyList<Course>> ListAsync(CancellationToken cancellationToken) =>
        await db.Courses.AsNoTracking().Include(course => course.Professor)
            .OrderBy(course => course.Code).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Course>> FindByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken) =>
        await db.Courses.AsNoTracking().Include(course => course.Professor)
            .Where(course => ids.Contains(course.Id)).OrderBy(course => course.Id).ToListAsync(cancellationToken);
}
