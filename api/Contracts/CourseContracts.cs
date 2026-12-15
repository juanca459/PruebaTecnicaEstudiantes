namespace University.Api.Contracts;

public sealed record CourseDto(int Id, string Code, string Name, int Credits, int ProfessorId, string ProfessorName);
public sealed record CourseListDto(IReadOnlyList<CourseDto> Items);
