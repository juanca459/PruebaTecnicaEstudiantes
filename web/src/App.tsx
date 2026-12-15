import { useCallback, useEffect, useMemo, useState } from "react";
import "./App.css";
import { AuthScreen } from "./features/auth/AuthScreen";
import { authenticate } from "./features/auth/authApi";
import type {
  AuthMode,
  Credentials,
  RegistrationDetails,
} from "./features/auth/authApi";
import { apiRequest } from "./lib/apiClient";
import type {
  AuthResponse,
  Classmate,
  Course,
  Enrollment,
  Page,
  StudentProfile,
  StudentRecord,
} from "./types/api";

function App() {
  const [token, setToken] = useState("");
  const [profile, setProfile] = useState<StudentProfile | null>(null);
  const [courses, setCourses] = useState<Course[]>([]);
  const [enrollment, setEnrollment] = useState<Enrollment>({
    courses: [],
    totalCredits: 0,
  });
  const [students, setStudents] = useState<Page<StudentRecord> | null>(null);
  const [classmates, setClassmates] = useState<{
    course: Course;
    names: Classmate[];
  } | null>(null);
  const [page, setPage] = useState(1);
  const [selected, setSelected] = useState<number[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");

  const loadWorkspace = useCallback(async (accessToken: string) => {
    return Promise.all([
      apiRequest<{ items: Course[] }>("/courses", accessToken),
      apiRequest<Enrollment>("/me/enrollment", accessToken),
    ]);
  }, []);

  useEffect(() => {
    if (!token) return;
    loadWorkspace(token)
      .then(([catalog, mine]) => {
        setCourses(catalog.items);
        setEnrollment(mine);
        setSelected(mine.courses.map((course) => course.id));
      })
      .catch((reason) =>
        setError(
          reason instanceof Error
            ? reason.message
            : "No se pudo cargar la información.",
        ),
      );
  }, [token, loadWorkspace]);

  // Sync the directory with the selected server-side page.
  useEffect(() => {
    if (!token) return;
    apiRequest<Page<StudentRecord>>(`/students?page=${page}&pageSize=10`, token)
      .then(setStudents)
      .catch((reason) =>
        setError(
          reason instanceof Error
            ? reason.message
            : "No se pudo cargar el directorio.",
        ),
      );
  }, [token, page]);
  const selectedCourses = useMemo(
    () => courses.filter((course) => selected.includes(course.id)),
    [courses, selected],
  );
  const professorConflict =
    new Set(selectedCourses.map((course) => course.professorId)).size !==
    selectedCourses.length;

  const handleAuthenticated = useCallback(
    async (
      authMode: AuthMode,
      credentials: Credentials | RegistrationDetails,
    ) => {
      const result: AuthResponse = await authenticate(authMode, credentials);
      setProfile(result.student);
      setToken(result.accessToken);
    },
    [],
  );

  function toggleCourse(course: Course) {
    setError("");
    setNotice("");
    setSelected((previous) => {
      if (previous.includes(course.id))
        return previous.filter((id) => id !== course.id);
      if (previous.length >= 3) {
        setError("Puedes seleccionar máximo tres materias.");
        return previous;
      }
      if (
        courses.some(
          (item) =>
            previous.includes(item.id) &&
            item.professorId === course.professorId,
        )
      ) {
        setError(`Ya elegiste otra materia con ${course.professorName}.`);
        return previous;
      }
      return [...previous, course.id];
    });
  }

  async function saveEnrollment() {
    setBusy(true);
    setError("");
    setNotice("");
    try {
      const result = await apiRequest<Enrollment>("/me/enrollment", token, {
        method: "PUT",
        body: JSON.stringify({ courseIds: selected }),
      });
      setEnrollment(result);
      setNotice("Tu inscripción quedó guardada.");
    } catch (reason) {
      setError(
        reason instanceof Error
          ? reason.message
          : "No se pudo guardar la inscripción.",
      );
    } finally {
      setBusy(false);
    }
  }

  async function showClassmates(course: Course) {
    setError("");
    setNotice("");
    try {
      const names = await apiRequest<Classmate[]>(
        `/me/enrollment/${course.id}/classmates`,
        token,
      );
      setClassmates({ course, names });
    } catch (reason) {
      setError(
        reason instanceof Error
          ? reason.message
          : "No se pudieron cargar los compañeros.",
      );
    }
  }

  function signOut() {
    setToken("");
    setProfile(null);
    setError("");
    setNotice("");
    setEnrollment({ courses: [], totalCredits: 0 });
    setSelected([]);
    setCourses([]);
    setStudents(null);
    setClassmates(null);
  }

  if (!token) return <AuthScreen onAuthenticate={handleAuthenticated} />;

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand">
          <div className="brand-mark small">U</div>
          <span>
            Portal<span className="brand-light"> académico</span>
          </span>
        </div>
        <div className="side-caption">MENÚ PRINCIPAL</div>
        <a className="nav-item active" href="#inscripcion">
          <span>▦</span> Inscripción
        </a>
        <a className="nav-item" href="#estudiantes">
          <span>♧</span> Directorio
        </a>
        <div className="side-note">
          <strong>Periodo académico</strong>
          <span>Inscripciones abiertas</span>
        </div>
        <div className="user-block">
          <div className="avatar">{profile?.firstName.slice(0, 1)}</div>
          <div className="user-meta">
            <strong>
              {profile?.firstName} {profile?.lastName}
            </strong>
            <span>{profile?.email}</span>
          </div>
          <button
            className="icon-button"
            title="Cerrar sesión"
            onClick={signOut}
          >
            ↪
          </button>
        </div>
      </aside>
      <main className="main-area">
        <header className="topbar">
          <div>
            <span className="breadcrumb">Portal académico</span>
            <span className="crumb-separator">/</span>
            <strong>Inscripción de materias</strong>
          </div>
          <span className="term-tag">PERIODO ACTUAL</span>
        </header>
        <div className="content">
          <section className="page-heading">
            <div>
              <p className="eyebrow">GESTIÓN ACADÉMICA</p>
              <h1>Planifica tu semestre</h1>
              <p className="muted">
                Elige hasta tres materias y revisa créditos y docentes antes de
                confirmar.
              </p>
            </div>
            <div className="semester-card">
              <span>INSCRIPCIÓN</span>
              <strong>Periodo actual</strong>
            </div>
          </section>
          {(error || notice) && (
            <div
              className={`alert ${error ? "error" : "success"}`}
              role="status"
            >
              {error || notice}
              <button
                onClick={() => {
                  setError("");
                  setNotice("");
                }}
              >
                ×
              </button>
            </div>
          )}
          <section className="summary-grid">
            <article className="summary-card">
              <div className="summary-icon blue">▤</div>
              <div>
                <span>Materias elegidas</span>
                <strong>
                  {selected.length}
                  <small> / 3</small>
                </strong>
              </div>
              <div className="summary-track">
                <i style={{ width: `${(selected.length / 3) * 100}%` }} />
              </div>
            </article>
            <article className="summary-card">
              <div className="summary-icon violet">◷</div>
              <div>
                <span>Créditos seleccionados</span>
                <strong>
                  {selected.length * 3}
                  <small> / 9 créditos</small>
                </strong>
              </div>
              <div className="summary-track">
                <i
                  className="violet-track"
                  style={{ width: `${(selected.length / 3) * 100}%` }}
                />
              </div>
            </article>
            <article className="summary-card professor-summary">
              <div className="summary-icon green">✓</div>
              <div>
                <span>Regla de docentes</span>
                <strong>
                  {professorConflict ? "Revisar selección" : "Sin cruces"}
                </strong>
              </div>
              <p>
                Cada docente puede impartir solo una materia por estudiante.
              </p>
            </article>
          </section>
          <section className="section-heading" id="inscripcion">
            <div>
              <div>
                <p className="eyebrow">CATÁLOGO</p>
                <h2>Materias disponibles</h2>
              </div>
              <span className="result-count">
                {courses.length} materias · 3 créditos cada una
              </span>
            </div>
            <p className="muted">
              Selecciona las materias que deseas cursar. Puedes cambiar tu
              elección antes de guardar.
            </p>
          </section>
          <div className="course-grid">
            {courses.map((course, index) => {
              const checked = selected.includes(course.id);
              const sameProfessor = selectedCourses.some(
                (item) =>
                  item.professorId === course.professorId &&
                  item.id !== course.id,
              );
              const blocked =
                (!checked && selected.length >= 3) ||
                (!checked && sameProfessor);
              return (
                <article
                  key={course.id}
                  className={`course-card ${checked ? "chosen" : ""}`}
                >
                  <div className="course-top">
                    <span className="course-code">{course.code}</span>
                    <span className={`course-number n${index % 5}`}>
                      0{index + 1}
                    </span>
                  </div>
                  <h3>{course.name}</h3>
                  <div className="professor">
                    <span className="professor-avatar">
                      {course.professorName
                        .split(" ")
                        .slice(0, 2)
                        .map((name) => name[0])
                        .join("")}
                    </span>
                    <div>
                      <small>DOCENTE</small>
                      <span>{course.professorName}</span>
                    </div>
                  </div>
                  <div className="course-footer">
                    <span>◷ &nbsp;3 créditos</span>
                    <button
                      aria-pressed={checked}
                      disabled={blocked && !checked}
                      className={checked ? "selected-button" : "select-button"}
                      onClick={() => toggleCourse(course)}
                    >
                      {checked ? "✓ Elegida" : "＋ Elegir"}
                    </button>
                  </div>
                </article>
              );
            })}
          </div>
          <section className="enrollment-bar">
            <div>
              <strong>Tu inscripción</strong>
              <span>
                {selected.length
                  ? selectedCourses.map((course) => course.code).join(" · ")
                  : "Aún no has seleccionado materias"}
              </span>
            </div>
            <button
              className="primary"
              onClick={saveEnrollment}
              disabled={busy || selected.length === 0 || professorConflict}
            >
              {busy ? "Guardando…" : "Guardar inscripción"} <span>→</span>
            </button>
          </section>
          {enrollment.courses.length > 0 && (
            <section className="my-courses">
              <div>
                <p className="eyebrow">MI HORARIO</p>
                <h2>Mis materias inscritas</h2>
                <p className="muted">
                  Consulta los nombres de los compañeros inscritos contigo.
                </p>
              </div>
              <div className="my-course-list">
                {enrollment.courses.map((course) => (
                  <button
                    key={course.id}
                    onClick={() => showClassmates(course)}
                  >
                    <span>
                      <strong>{course.name}</strong>
                      <small>
                        {course.code} · {course.professorName}
                      </small>
                    </span>
                    <span className="view-names">Ver compañeros →</span>
                  </button>
                ))}
              </div>
            </section>
          )}
          <section
            className="section-heading directory-heading"
            id="estudiantes"
          >
            <div>
              <div>
                <p className="eyebrow">COMUNIDAD</p>
                <h2>Directorio de estudiantes</h2>
              </div>
              <span className="result-count">
                {students?.totalItems ?? 0} registros
              </span>
            </div>
            <p className="muted">
              Consulta estudiantes y las materias en las que se inscribieron.
            </p>
          </section>
          <div className="table-card">
            <div className="table-head">
              <strong>Estudiantes</strong>
              <span>
                Página {students?.page ?? page} de {students?.totalPages ?? 0}
              </span>
            </div>
            <div className="table-scroll">
              <table>
                <thead>
                  <tr>
                    <th>ESTUDIANTE</th>
                    <th>MATERIAS INSCRITAS</th>
                    <th>DETALLE</th>
                  </tr>
                </thead>
                <tbody>
                  {students?.items.map((student, index) => (
                    <tr key={`${student.fullName}-${index}`}>
                      <td>
                        <span className="table-avatar">
                          {student.fullName.slice(0, 1)}
                        </span>
                        {student.fullName}
                      </td>
                      <td>
                        {student.courses.length ? (
                          student.courses.join(", ")
                        ) : (
                          <span className="muted">Sin materias</span>
                        )}
                      </td>
                      <td>
                        <span className="record-pill">Registro académico</span>
                      </td>
                    </tr>
                  ))}
                  {students?.items.length === 0 && (
                    <tr>
                      <td colSpan={3} className="empty-cell">
                        Todavía no hay registros para mostrar.
                      </td>
                    </tr>
                  )}
                </tbody>
              </table>
            </div>
            <div className="pagination">
              <span>
                Mostrando {students?.items.length ?? 0} de{" "}
                {students?.totalItems ?? 0} estudiantes
              </span>
              <div>
                <button
                  disabled={page <= 1}
                  onClick={() => setPage((value) => value - 1)}
                >
                  ← Anterior
                </button>
                <button
                  disabled={!students || page >= students.totalPages}
                  onClick={() => setPage((value) => value + 1)}
                >
                  Siguiente →
                </button>
              </div>
            </div>
          </div>
          {classmates && (
            <div className="modal-backdrop" onClick={() => setClassmates(null)}>
              <section
                className="modal"
                onClick={(event) => event.stopPropagation()}
              >
                <button
                  className="modal-close"
                  onClick={() => setClassmates(null)}
                >
                  ×
                </button>
                <p className="eyebrow">COMPAÑEROS</p>
                <h2>{classmates.course.name}</h2>
                <p className="muted">
                  Solo se muestran los nombres de estudiantes inscritos en esta
                  materia.
                </p>
                <ul>
                  {classmates.names.length ? (
                    classmates.names.map((person, index) => (
                      <li key={`${person.fullName}-${index}`}>
                        <span className="table-avatar">
                          {person.fullName.slice(0, 1)}
                        </span>
                        {person.fullName}
                      </li>
                    ))
                  ) : (
                    <li className="muted">
                      Aún no hay otros estudiantes inscritos.
                    </li>
                  )}
                </ul>
              </section>
            </div>
          )}
          <footer className="page-footer">
            Portal académico <span>·</span> Inscripción simple y transparente
          </footer>
        </div>
      </main>
    </div>
  );
}

export default App;
