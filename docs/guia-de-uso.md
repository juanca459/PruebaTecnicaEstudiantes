# Guía de uso

## Crear una cuenta

1. Abre el portal en `http://localhost:5173`.
2. Elige **Crear una cuenta**.
3. Escribe nombre, apellido, correo y una contraseña de al menos 12 caracteres.
4. Pulsa **Crear cuenta**. Si el correo ya está registrado, inicia sesión con esa cuenta.

## Inscribir materias

1. Revisa el catálogo, los créditos y el docente de cada materia.
2. Elige hasta tres materias. La aplicación impide seleccionar dos materias del mismo docente.
3. Confirma la selección con **Guardar inscripción**.
4. En **Mis materias inscritas**, abre una materia para consultar los nombres de sus compañeros.
5. Para retirar una materia, desmárcala y guarda. Para cancelar toda la inscripción, desmarca todas y pulsa **Retirar todas**.

El servidor vuelve a validar las reglas antes de guardar. Si otro estudiante ya cambió el catálogo o la selección no cumple una regla, el portal muestra el motivo y permite corregirla.

## Consultar el directorio

En **Directorio de estudiantes** se muestran nombres y materias inscritas, con navegación por páginas. El correo y la contraseña no se publican.

## Administrar la cuenta

Selecciona el bloque con tu nombre en la parte inferior del menú para editar nombre y apellido. La eliminación está en la misma ventana y pide confirmación; también borra las inscripciones asociadas.

La sesión permanece activa al recargar la pestaña mientras el token siga vigente. Usa **Cerrar sesión** al terminar; esa acción elimina la sesión guardada en el navegador.

## Desarrollo local

Se usa SQL Server en `localhost\SQLEXPRESS` y la base `PruebaTecnica`. Si se necesita revisar la base en SSMS, actualiza el nodo **Bases de datos** y despliega `PruebaTecnica`; las tablas de la aplicación aparecen con nombres en español. `__EFMigrationsHistory` es una tabla interna de EF Core.
