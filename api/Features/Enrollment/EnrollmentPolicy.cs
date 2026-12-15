using University.Api.Domain;

namespace University.Api.Features.Enrollment;

public static class EnrollmentPolicy
{
    public const int MaximumCourses = 3;
    public const int CreditsPerCourse = 3;

    public static void Validate(IReadOnlyCollection<Course> courses)
    {
        if (courses.Count > MaximumCourses)
            throw new EnrollmentRuleException("Solo puedes inscribir hasta tres materias (9 créditos).");

        if (courses.Any(course => course.Credits != CreditsPerCourse))
            throw new EnrollmentRuleException("Cada materia debe equivaler a tres créditos.");

        if (courses.Select(course => course.ProfessorId).Distinct().Count() != courses.Count)
            throw new EnrollmentRuleException("No puedes inscribir dos materias impartidas por el mismo profesor.");
    }
}

public sealed class EnrollmentRuleException(string message) : Exception(message);
