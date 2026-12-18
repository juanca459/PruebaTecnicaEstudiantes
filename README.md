# Inscripción de estudiantes

Aplicación de inscripción académica desarrollada con ASP.NET Core, React y SQL Server 2019. La interfaz y los mensajes dirigidos al estudiante están en español.

## Requisitos

- .NET 10 SDK
- Node.js y npm
- SQL Server 2019; la configuración local usa la instancia `SQLEXPRESS`
- Visual Studio Code (opcional)

## Ejecutar en local

### 1. Configurar la firma de sesiones

La API lee la clave JWT desde User Secrets; no se incluye en el repositorio. En PowerShell, desde la carpeta raíz del proyecto, genera una clave local:

```powershell
$keyBytes = [System.Security.Cryptography.RandomNumberGenerator]::GetBytes(48)
$jwtKey = [Convert]::ToBase64String($keyBytes)
dotnet user-secrets set "Jwt:SigningKey" $jwtKey --project api
```

La configuración de desarrollo apunta a `.\SQLEXPRESS` y a la base `PruebaTecnica`. El usuario de Windows debe tener acceso a esa instancia. Al iniciar en entorno `Development`, EF Core aplica las migraciones y crea el catálogo inicial si está vacío.

### 2. Iniciar la API

Desde la raíz:

```powershell
dotnet run --project api/University.Api.csproj
```

La API escucha en `http://localhost:5234`. La documentación interactiva está en `http://localhost:5234/swagger`.

### 3. Iniciar el sitio

En otra terminal:

```powershell
cd web
npm ci
npm run dev
```

Abre la dirección que muestra Vite, normalmente `http://localhost:5173`. Vite reenvía las solicitudes `/api` a la API local.

## Reglas implementadas

- Hay 10 materias, distribuidas entre 5 docentes; cada docente imparte 2 materias.
- Cada materia equivale a 3 créditos.
- Cada estudiante puede inscribir hasta 3 materias (9 créditos).
- No se permiten dos materias del mismo docente en una inscripción.
- La lista de estudiantes es paginada; la consulta de compañeros devuelve solo nombres y exige que el solicitante esté inscrito en esa materia.
- Las contraseñas se almacenan con `PasswordHasher`; la API entrega sesiones JWT y limita solicitudes de autenticación.

## Base de datos

La base local se llama `PruebaTecnica`. Las tablas de la aplicación son `Estudiantes`, `Docentes`, `Materias` e `Inscripciones`. La tabla `__EFMigrationsHistory` pertenece a EF Core.

Las migraciones de desarrollo se aplican al iniciar la API. La migración de nombres renombra las tablas existentes y conserva sus registros. Las reglas de nombres y créditos también se refuerzan con restricciones de SQL Server. El directorio y la consulta protegida de compañeros usan procedimientos almacenados con parámetros; el directorio tiene un índice por apellido y nombre para apoyar la paginación.

## Comprobaciones

Desde la raíz del proyecto:

```powershell
dotnet test tests/University.Api.Tests/University.Api.Tests.csproj
dotnet build api/University.Api.csproj
cd web
npm run lint
npm run build
```

La prueba unitaria cubre normalización y almacenamiento de contraseñas, correo duplicado, autenticación y reglas de inscripción. La integración local requiere SQL Server: al iniciar la API, EF Core aplica las migraciones y permite recorrer registro, inscripción, compañeros y directorio desde el sitio.

## Diseño del servidor

Los controladores reciben las solicitudes HTTP; los servicios concentran la lógica del dominio; los repositorios encapsulan consultas de estudiantes y materias; EF Core administra persistencia y migraciones. Los endpoints y códigos de respuesta están descritos en [docs/api.md](docs/api.md). Los pasos del estudiante están en [docs/guia-de-uso.md](docs/guia-de-uso.md).
