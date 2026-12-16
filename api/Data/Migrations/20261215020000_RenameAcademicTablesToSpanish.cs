using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace University.Api.Data.Migrations;

/// <inheritdoc />
public partial class RenameAcademicTablesToSpanish : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameTable(name: "Courses", newName: "Materias");
        migrationBuilder.RenameTable(name: "Enrollments", newName: "Inscripciones");
        migrationBuilder.RenameTable(name: "Professors", newName: "Docentes");
        migrationBuilder.RenameTable(name: "Students", newName: "Estudiantes");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameTable(name: "Materias", newName: "Courses");
        migrationBuilder.RenameTable(name: "Inscripciones", newName: "Enrollments");
        migrationBuilder.RenameTable(name: "Docentes", newName: "Professors");
        migrationBuilder.RenameTable(name: "Estudiantes", newName: "Students");
    }
}
