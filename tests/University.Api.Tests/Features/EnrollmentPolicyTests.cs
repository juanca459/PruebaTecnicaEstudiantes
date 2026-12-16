using University.Api.Domain;
using University.Api.Features.Enrollment;

namespace University.Api.Tests.Features;

public sealed class EnrollmentPolicyTests
{
    [Fact]
    public void AcceptsThreeCoursesFromDifferentProfessors()
    {
        var courses = new[] { Course(1, 3), Course(2, 3), Course(3, 3) };

        EnrollmentPolicy.Validate(courses);
    }

    [Fact]
    public void RejectsMoreThanThreeCourses()
    {
        var courses = new[] { Course(1, 3), Course(2, 3), Course(3, 3), Course(4, 3) };

        Assert.Throws<EnrollmentRuleException>(() => EnrollmentPolicy.Validate(courses));
    }

    [Fact]
    public void RejectsTwoCoursesFromSameProfessor()
    {
        var courses = new[] { Course(1, 3), Course(1, 3) };

        Assert.Throws<EnrollmentRuleException>(() => EnrollmentPolicy.Validate(courses));
    }

    [Fact]
    public void RejectsCoursesThatAreNotThreeCredits()
    {
        var courses = new[] { Course(1, 2) };

        Assert.Throws<EnrollmentRuleException>(() => EnrollmentPolicy.Validate(courses));
    }

    private static Course Course(int professorId, int credits) => new()
    {
        Code = $"MAT-{professorId}-{credits}",
        Name = "Materia de prueba",
        Credits = credits,
        ProfessorId = professorId,
    };
}
