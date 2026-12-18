using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace University.Api.Data.Migrations;

/// <inheritdoc />
public partial class AddStudentDirectoryIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_Estudiantes_ApellidoNombre",
            table: "Estudiantes",
            columns: new[] { "LastName", "FirstName" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Estudiantes_ApellidoNombre",
            table: "Estudiantes");
    }
}
