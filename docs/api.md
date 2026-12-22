# API de inscripción

La API usa JSON. Las rutas protegidas requieren `Authorization: Bearer <token>`, obtenido al registrarse o iniciar sesión. En desarrollo se puede consultar y probar en `/swagger`.

## Sesión

| Método y ruta | Uso | Respuesta principal |
|---|---|---|
| `POST /api/auth/register` | Crear cuenta con nombre, apellido, correo y contraseña | `201` y perfil con token |
| `POST /api/auth/login` | Iniciar sesión | `200` y perfil con token |
| `GET /api/me` | Consultar el perfil propio | `200` |
| `PUT /api/me` | Actualizar nombre y apellido propios | `200` |
| `DELETE /api/me` | Eliminar la cuenta propia | `204` |

Para el registro, la contraseña debe tener entre 12 y 128 caracteres. El correo se normaliza y no puede repetirse. La contraseña nunca se devuelve en una respuesta.

Ejemplo de registro:

```json
{
  "firstName": "Ana",
  "lastName": "Pérez",
  "email": "ana@example.com",
  "password": "UnaClaveSegura12!"
}
```

## Materias e inscripción

| Método y ruta | Uso | Respuesta principal |
|---|---|---|
| `GET /api/courses` | Consultar las materias y sus docentes | `200` |
| `GET /api/me/enrollment` | Consultar la inscripción propia | `200` |
| `PUT /api/me/enrollment` | Reemplazar la selección propia | `200` |
| `DELETE /api/me/enrollment/{courseId}` | Retirar una materia propia | `200` |
| `GET /api/me/enrollment/{courseId}/classmates` | Ver compañeros de una materia propia | `200` |

El cuerpo de `PUT /api/me/enrollment` tiene este formato:

```json
{ "courseIds": [1, 3, 5] }
```

La operación se valida en el servidor y se guarda dentro de una transacción. Se rechazan más de tres materias, identificadores repetidos, materias inexistentes, créditos distintos de tres y dos materias del mismo docente.

## Directorio

`GET /api/students?page=1&pageSize=20` devuelve una página con nombres y materias inscritas. El tamaño permitido es de 1 a 50 registros.

El directorio se consulta mediante el procedimiento `dbo.ListarDirectorioEstudiantes`, que entrega el total y la página solicitada. El cálculo del desplazamiento usa `bigint` para admitir valores altos de página sin desbordar un entero. El índice `IX_Estudiantes_ApellidoNombre` respalda el orden de las páginas.

La consulta de compañeros solo responde si el estudiante solicitante está inscrito en esa materia. En esa respuesta se muestran nombres, sin correo ni otros datos de contacto.
La consulta se realiza con `dbo.ObtenerCompanerosMateria`; el procedimiento vuelve a comprobar la inscripción antes de entregar los nombres.

## Reglas en SQL Server

Además de las validaciones de la API, la base impide guardar nombres vacíos en `Estudiantes` y materias que no tengan exactamente tres créditos en `Materias`. Las restricciones se aplican mediante la migración `20261215030000_AddEnrollmentRulesAndClassmatesProcedure`.

## Errores

Las fallas se devuelven como `application/problem+json`, con `status`, `title` y `detail`.

- `400`: datos inválidos o regla de inscripción incumplida.
- `401`: sesión ausente, vencida o credenciales incorrectas.
- `404`: recurso no encontrado o materia ajena al estudiante.
- `409`: correo duplicado.
- `429`: límite temporal de solicitudes de autenticación.
- `500`: error inesperado; el detalle interno no se expone al cliente.

La API incluye encabezados para impedir la interpretación de tipos MIME, bloquear su inserción en marcos ajenos y limitar permisos de cámara, micrófono y geolocalización.
