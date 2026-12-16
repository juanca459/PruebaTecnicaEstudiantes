using System.Data;
using Microsoft.EntityFrameworkCore;
using University.Api.Contracts;
using University.Api.Data;
using University.Api.Domain;
using University.Api.Features.Enrollment;

namespace University.Api.Services;

public sealed class EnrollmentService(UniversityDbContext db)
{
    public async Task<EnrollmentDto> GetAsync(int studentId, CancellationToken cancellationToken)
    {
        var courses = await db.Enrollments.AsNoTracking()
            .Where(enrollment => enrollment.StudentId == studentId)
            .Include(enrollment => enrollment.Course).ThenInclude(course => course.Professor)
            .OrderBy(enrollment => enrollment.Course.Code)
            .Select(enrollment => enrollment.Course)
            .ToListAsync(cancellationToken);
        return CreateDto(studentId, courses);
    }

    public async Task<EnrollmentDto> ReplaceAsync(int studentId, IReadOnlyList<int>? courseIds, CancellationToken cancellationToken)
    {
        if (courseIds is null) throw new EnrollmentRuleException("Selecciona las materias que quieres inscribir.");
        if (courseIds.Count > EnrollmentPolicy.MaximumCourses)
            throw new EnrollmentRuleException("Solo puedes inscribir hasta tres materias (9 créditos).");
        if (courseIds.Any(id => id <= 0) || courseIds.Distinct().Count() != courseIds.Count)
            throw new EnrollmentRuleException("La lista de materias contiene identificadores inválidos o repetidos.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var student = await db.Students.FromSqlInterpolated(
                $"SELECT * FROM dbo.Estudiantes WITH (UPDLOCK, HOLDLOCK) WHERE Id = {studentId}")
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("No se encontró la cuenta del estudiante.");

        var courses = courseIds.Count == 0
            ? new List<Course>()
            : await db.Courses.AsNoTracking().Include(course => course.Professor)
                .Where(course => courseIds.Contains(course.Id)).ToListAsync(cancellationToken);
        if (courses.Count != courseIds.Count)
            throw new EnrollmentRuleException("Una o más materias ya no están disponibles.");
        EnrollmentPolicy.Validate(courses);

        var existing = await db.Enrollments.Where(enrollment => enrollment.StudentId == studentId)
            .ToListAsync(cancellationToken);
        var requestedIds = courseIds.ToHashSet();
        var existingIds = existing.Select(item => item.CourseId).ToHashSet();
        db.Enrollments.RemoveRange(existing.Where(item => !requestedIds.Contains(item.CourseId)));
        foreach (var course in courses.Where(course => !existingIds.Contains(course.Id)))
            db.Enrollments.Add(new Enrollment { StudentId = student.Id, CourseId = course.Id, EnrolledAtUtc = DateTime.UtcNow });
        student.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return CreateDto(studentId, courses);
    }

    public async Task<EnrollmentDto> RemoveCourseAsync(int studentId, int courseId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var student = await db.Students.FromSqlInterpolated(
                $"SELECT * FROM dbo.Estudiantes WITH (UPDLOCK, HOLDLOCK) WHERE Id = {studentId}")
            .SingleOrDefaultAsync(cancellationToken);
        if (student is null) throw new NotFoundException("No se encontró la cuenta del estudiante.");

        var enrollment = await db.Enrollments.SingleOrDefaultAsync(
            item => item.StudentId == studentId && item.CourseId == courseId, cancellationToken);
        if (enrollment is null) throw new NotFoundException("No tienes esa materia inscrita.");
        db.Enrollments.Remove(enrollment);
        student.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(studentId, cancellationToken);
    }

    public async Task<IReadOnlyList<ClassmateDto>> GetClassmatesAsync(int studentId, int courseId, CancellationToken cancellationToken)
    {
        var isEnrolled = await db.Enrollments.AnyAsync(
            enrollment => enrollment.StudentId == studentId && enrollment.CourseId == courseId, cancellationToken);
        if (!isEnrolled) throw new NotFoundException("No tienes inscrita esa materia.");

        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "dbo.ObtenerCompanerosMateria";
            command.CommandType = CommandType.StoredProcedure;

            var studentParameter = command.CreateParameter();
            studentParameter.ParameterName = "@EstudianteId";
            studentParameter.DbType = DbType.Int32;
            studentParameter.Value = studentId;
            command.Parameters.Add(studentParameter);

            var courseParameter = command.CreateParameter();
            courseParameter.ParameterName = "@MateriaId";
            courseParameter.DbType = DbType.Int32;
            courseParameter.Value = courseId;
            command.Parameters.Add(courseParameter);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var classmates = new List<ClassmateDto>();
            while (await reader.ReadAsync(cancellationToken))
                classmates.Add(new ClassmateDto(reader.GetString(0)));

            return classmates;
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    public async Task<PagedResult<StudentRecordDto>> ListStudentRecordsAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        if (page < 1) throw new EnrollmentRuleException("La página debe ser mayor que cero.");
        if (pageSize is < 1 or > 50) throw new EnrollmentRuleException("El tamaño de página debe estar entre 1 y 50.");

        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "dbo.ListarDirectorioEstudiantes";
            command.CommandType = CommandType.StoredProcedure;

            var pageParameter = command.CreateParameter();
            pageParameter.ParameterName = "@Pagina";
            pageParameter.DbType = DbType.Int32;
            pageParameter.Value = page;
            command.Parameters.Add(pageParameter);

            var pageSizeParameter = command.CreateParameter();
            pageSizeParameter.ParameterName = "@TamanoPagina";
            pageSizeParameter.DbType = DbType.Int32;
            pageSizeParameter.Value = pageSize;
            command.Parameters.Add(pageSizeParameter);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var total = await reader.ReadAsync(cancellationToken) ? reader.GetInt32(0) : 0;
            var items = new List<StudentRecordDto>();
            if (await reader.NextResultAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                    items.Add(new StudentRecordDto(reader.GetString(0),
                        reader.GetString(1).Length == 0 ? [] : reader.GetString(1).Split(", ")));
            }

            var pages = total == 0 ? 0 : (int)Math.Ceiling((double)total / pageSize);
            return new PagedResult<StudentRecordDto>(items, page, pageSize, total, pages);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private static EnrollmentDto CreateDto(int studentId, IReadOnlyCollection<Course> courses)
    {
        var courseDtos = courses.OrderBy(course => course.Code).Select(CourseService.ToDto).ToArray();
        return new EnrollmentDto(studentId, courseDtos, courseDtos.Sum(course => course.Credits));
    }
}
