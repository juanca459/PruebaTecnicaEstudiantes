using System.ComponentModel.DataAnnotations;

namespace University.Api.Contracts;

public sealed record ReplaceEnrollmentRequest([property: Required] IReadOnlyList<int> CourseIds);
public sealed record EnrollmentDto(int StudentId, IReadOnlyList<CourseDto> Courses, int TotalCredits);
public sealed record ClassmateDto(string FullName);
public sealed record StudentRecordDto(string FullName, IReadOnlyList<string> Courses);
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems, int TotalPages);
