using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace University.Api.Data.Migrations;

/// <inheritdoc />
public partial class AddEnrollmentRulesAndClassmatesProcedure : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddCheckConstraint(
            name: "CK_Estudiantes_NombresNoVacios",
            table: "Estudiantes",
            sql: "LEN(LTRIM(RTRIM([FirstName]))) > 0 AND LEN(LTRIM(RTRIM([LastName]))) > 0");
        migrationBuilder.AddCheckConstraint(
            name: "CK_Materias_TresCreditos",
            table: "Materias",
            sql: "[Credits] = 3");

        migrationBuilder.Sql("""
            CREATE OR ALTER PROCEDURE dbo.ObtenerCompanerosMateria
                @EstudianteId int,
                @MateriaId int
            AS
            BEGIN
                SET NOCOUNT ON;

                IF NOT EXISTS (
                    SELECT 1
                    FROM dbo.Inscripciones
                    WHERE StudentId = @EstudianteId AND CourseId = @MateriaId
                )
                    THROW 51001, 'El estudiante no tiene inscrita esta materia.', 1;

                SELECT CONCAT(estudiante.FirstName, N' ', estudiante.LastName) AS NombreCompleto
                FROM dbo.Inscripciones AS inscripcion
                INNER JOIN dbo.Estudiantes AS estudiante ON estudiante.Id = inscripcion.StudentId
                WHERE inscripcion.CourseId = @MateriaId
                  AND inscripcion.StudentId <> @EstudianteId
                ORDER BY estudiante.LastName, estudiante.FirstName;
            END;
            """);

        migrationBuilder.Sql("""
            CREATE OR ALTER PROCEDURE dbo.ListarDirectorioEstudiantes
                @Pagina int,
                @TamanoPagina int
            AS
            BEGIN
                SET NOCOUNT ON;

                IF @Pagina < 1 OR @TamanoPagina < 1 OR @TamanoPagina > 50
                    THROW 51002, 'Los parámetros de paginación no son válidos.', 1;

                SELECT COUNT(*) AS TotalRegistros
                FROM dbo.Estudiantes;

                ;WITH EstudiantesPaginados AS
                (
                    SELECT Id, FirstName, LastName
                    FROM dbo.Estudiantes
                    ORDER BY LastName, FirstName
                    OFFSET CONVERT(bigint, @Pagina - 1) * @TamanoPagina ROWS
                    FETCH NEXT @TamanoPagina ROWS ONLY
                )
                SELECT CONCAT(estudiante.FirstName, N' ', estudiante.LastName) AS NombreCompleto,
                       COALESCE(
                           STRING_AGG(CONVERT(nvarchar(max), materia.Name), N', ')
                               WITHIN GROUP (ORDER BY materia.Code),
                           N''
                       ) AS Materias
                FROM EstudiantesPaginados AS estudiante
                LEFT JOIN dbo.Inscripciones AS inscripcion ON inscripcion.StudentId = estudiante.Id
                LEFT JOIN dbo.Materias AS materia ON materia.Id = inscripcion.CourseId
                GROUP BY estudiante.Id, estudiante.FirstName, estudiante.LastName
                ORDER BY estudiante.LastName, estudiante.FirstName;
            END;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.ObtenerCompanerosMateria;");
        migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.ListarDirectorioEstudiantes;");
        migrationBuilder.DropCheckConstraint(
            name: "CK_Materias_TresCreditos",
            table: "Materias");
        migrationBuilder.DropCheckConstraint(
            name: "CK_Estudiantes_NombresNoVacios",
            table: "Estudiantes");
    }
}
