using Microsoft.EntityFrameworkCore;
using University.Api.Domain;

namespace University.Api.Data;

public sealed class UniversityDbContext(DbContextOptions<UniversityDbContext> options) : DbContext(options)
{
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Professor> Professors => Set<Professor>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Student>(entity =>
        {
            entity.ToTable("Estudiantes", table => table.HasCheckConstraint(
                "CK_Estudiantes_NombresNoVacios",
                "LEN(LTRIM(RTRIM([FirstName]))) > 0 AND LEN(LTRIM(RTRIM([LastName]))) > 0"));
            entity.HasKey(student => student.Id);
            entity.Property(student => student.FirstName).HasMaxLength(80).IsRequired();
            entity.Property(student => student.LastName).HasMaxLength(100).IsRequired();
            entity.Property(student => student.Email).HasMaxLength(180).IsRequired();
            entity.Property(student => student.PasswordHash).HasMaxLength(500).IsRequired();
            entity.HasIndex(student => student.Email).IsUnique();
            entity.HasIndex(student => new { student.LastName, student.FirstName })
                .HasDatabaseName("IX_Estudiantes_ApellidoNombre");
        });

        modelBuilder.Entity<Professor>(entity =>
        {
            entity.ToTable("Docentes");
            entity.HasKey(professor => professor.Id);
            entity.Property(professor => professor.FullName).HasMaxLength(140).IsRequired();
        });

        modelBuilder.Entity<Course>(entity =>
        {
            entity.ToTable("Materias", table => table.HasCheckConstraint(
                "CK_Materias_TresCreditos",
                "[Credits] = 3"));
            entity.HasKey(course => course.Id);
            entity.Property(course => course.Code).HasMaxLength(20).IsRequired();
            entity.Property(course => course.Name).HasMaxLength(120).IsRequired();
            entity.HasIndex(course => course.Code).IsUnique();
            entity.HasOne(course => course.Professor).WithMany(professor => professor.Courses)
                .HasForeignKey(course => course.ProfessorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Enrollment>(entity =>
        {
            entity.ToTable("Inscripciones");
            entity.HasKey(enrollment => new { enrollment.StudentId, enrollment.CourseId });
            entity.HasIndex(enrollment => enrollment.CourseId);
            entity.HasOne(enrollment => enrollment.Student).WithMany(student => student.Enrollments)
                .HasForeignKey(enrollment => enrollment.StudentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(enrollment => enrollment.Course).WithMany(course => course.Enrollments)
                .HasForeignKey(enrollment => enrollment.CourseId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
