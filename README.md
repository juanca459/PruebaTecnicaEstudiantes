# Prueba técnica: inscripción de estudiantes

Aplicación web para inscripción de materias con API en ASP.NET Core, interfaz en React y persistencia en SQL Server 2019.

## Requisitos locales

- .NET 10 SDK
- Node.js 26 LTS y npm
- SQL Server 2019 (la instancia local `SQLEXPRESS` está instalada)
- VS Code, Git y `sqlcmd`

La prueba especifica que cada materia vale 3 créditos, el estudiante puede escoger hasta 3, hay 10 materias repartidas entre 5 profesores (2 materias por profesor), y no se permiten dos materias del mismo profesor. Los estudiantes podrán consultar los registros académicos publicados y solo verán nombres al consultar compañeros de sus propias materias.
