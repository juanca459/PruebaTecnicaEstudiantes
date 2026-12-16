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

La consulta de compañeros solo responde si el estudiante solicitante está inscrito en esa materia. En esa respuesta se muestran nombres, sin correo ni otros datos de contacto.

## Errores

Las fallas se devuelven como `application/problem+json`, con `status`, `title` y `detail`.

- `400`: datos inválidos o regla de inscripción incumplida.
- `401`: sesión ausente, vencida o credenciales incorrectas.
- `404`: recurso no encontrado o materia ajena al estudiante.
- `409`: correo duplicado.
- `429`: límite temporal de solicitudes de autenticación.
- `500`: error inesperado; el detalle interno no se expone al cliente.
