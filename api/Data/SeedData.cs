using Microsoft.EntityFrameworkCore;
using University.Api.Domain;

namespace University.Api.Data;

public static class SeedData
{
    private static readonly (string Code, string Name, string Professor)[] Courses =
    [
        ("MAT-101", "Matemáticas", "Ana Martínez"),
        ("MAT-102", "Estadística", "Ana Martínez"),
        ("PRO-101", "Fundamentos de programación", "Carlos Gómez"),
        ("PRO-102", "Programación web", "Carlos Gómez"),
        ("BD-101", "Bases de datos", "Lucía Ramírez"),
        ("BD-102", "Analítica de datos", "Lucía Ramírez"),
        ("ADM-101", "Administración", "Jorge Torres"),
        ("ADM-102", "Emprendimiento", "Jorge Torres"),
        ("COM-101", "Comunicación", "María Rojas"),
        ("COM-102", "Ética profesional", "María Rojas"),
    ];

    public static async Task InitializeAsync(UniversityDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.Courses.AnyAsync(cancellationToken)) return;

        var professorNames = Courses.Select(course => course.Professor).Distinct().ToArray();
        var professors = professorNames.ToDictionary(name => name, name => new Professor { FullName = name });
        db.Professors.AddRange(professors.Values);
        db.Courses.AddRange(Courses.Select(course => new Course
        {
            Code = course.Code,
            Name = course.Name,
            Credits = 3,
            Professor = professors[course.Professor],
        }));
        await db.SaveChangesAsync(cancellationToken);
    }
}
