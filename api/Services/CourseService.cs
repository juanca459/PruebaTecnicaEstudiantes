using University.Api.Contracts;
using University.Api.Repositories;

namespace University.Api.Services;

public sealed class CourseService(ICourseRepository courses)
{
    public async Task<CourseListDto> ListAsync(CancellationToken cancellationToken)
    {
        var results = await courses.ListAsync(cancellationToken);
        return new CourseListDto(results.Select(ToDto).ToArray());
    }

    internal static CourseDto ToDto(Domain.Course course) =>
        new(course.Id, course.Code, course.Name, course.Credits, course.ProfessorId, course.Professor.FullName);
}
