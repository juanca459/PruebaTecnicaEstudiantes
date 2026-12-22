import { useCallback, useEffect, useMemo, useState } from "react";
import type { FormEvent } from "react";
import educatorImage from "./assets/educator.png";
import graduateImage from "./assets/graduate.png";
import directoryImage from "./assets/seo.png";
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

const sessionKey = "prueba-tecnica.session";

function App() {
  const [token, setToken] = useState(
    () => sessionStorage.getItem(sessionKey) ?? "",
  );
  const [profile, setProfile] = useState<StudentProfile | null>(null);
  const [courses, setCourses] = useState<Course[]>([]);
  const [enrollment, setEnrollment] = useState<Enrollment>({
    courses: [],
    totalCredits: 0,
  });
  const [students, setStudents] = useState<Page<StudentRecord> | null>(null);
  const [directoryStatus, setDirectoryStatus] = useState<
    "loading" | "ready" | "error"
  >("loading");
  const [directoryReload, setDirectoryReload] = useState(0);
  const [classmates, setClassmates] = useState<{
    course: Course;
    names: Classmate[];
  } | null>(null);
  const [accountOpen, setAccountOpen] = useState(false);
  const [classmatesLoading, setClassmatesLoading] = useState<number | null>(null);
  const [page, setPage] = useState(1);
  const [selected, setSelected] = useState<number[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");

  useEffect(() => {
    if (!classmates && !accountOpen) return;
    function closeOnEscape(event: KeyboardEvent) {
      if (event.key !== "Escape") return;
      setClassmates(null);
      setAccountOpen(false);
    }
    window.addEventListener("keydown", closeOnEscape);
    return () => window.removeEventListener("keydown", closeOnEscape);
  }, [classmates, accountOpen]);

  const loadWorkspace = useCallback(async (accessToken: string) => {
    return Promise.all([
      apiRequest<{ items: Course[] }>("/courses", accessToken),
      apiRequest<Enrollment>("/me/enrollment", accessToken),
    ]);
  }, []);

  useEffect(() => {
    if (!token) return;
    let cancelled = false;
    loadWorkspace(token)
      .then(([catalog, mine]) => {
        if (cancelled) return;
        setCourses(catalog.items);
        setEnrollment(mine);
        setSelected(mine.courses.map((course) => course.id));
      })
      .catch((reason) => {
        if (cancelled) return;
        setError(
          reason instanceof Error
            ? reason.message
            : "No se pudo cargar la información.",
        );
      });
    return () => {
      cancelled = true;
    };
  }, [token, loadWorkspace]);

  // Sync the directory with the selected server-side page.
  useEffect(() => {
    if (!token) return;
    let cancelled = false;
    apiRequest<Page<StudentRecord>>(`/students?page=${page}&pageSize=10`, token)
      .then((result) => {
        if (cancelled) return;
        setStudents(result);
        setDirectoryStatus("ready");
      })
      .catch((reason) => {
        if (cancelled) return;
        setDirectoryStatus("error");
        setError(
          reason instanceof Error
            ? reason.message
            : "No se pudo cargar el directorio.",
        );
      });
    return () => {
      cancelled = true;
    };
  }, [token, page, directoryReload]);
  const selectedCourses = useMemo(
    () => courses.filter((course) => selected.includes(course.id)),
    [courses, selected],
  );
  const professorConflict =
    new Set(selectedCourses.map((course) => course.professorId)).size !==
    selectedCourses.length;
  const enrollmentChanged = useMemo(() => {
    const current = enrollment.courses.map((course) => course.id).sort((a, b) => a - b);
    const next = [...selected].sort((a, b) => a - b);
    return current.length !== next.length || current.some((id, index) => id !== next[index]);
  }, [enrollment.courses, selected]);

  useEffect(() => {
    if (!token || profile) return;
    let cancelled = false;
    apiRequest<StudentProfile>("/me", token)
      .then((student) => {
        if (!cancelled) setProfile(student);
      })
      .catch(() => {
        if (cancelled) return;
        sessionStorage.removeItem(sessionKey);
        setToken("");
      });
    return () => {
      cancelled = true;
    };
  }, [token, profile]);

  const handleAuthenticated = useCallback(
    async (
      authMode: AuthMode,
      credentials: Credentials | RegistrationDetails,
    ) => {
      const result: AuthResponse = await authenticate(authMode, credentials);
      sessionStorage.setItem(sessionKey, result.accessToken);
      setProfile(result.student);
      setDirectoryStatus("loading");
      setToken(result.accessToken);
    },
    [],
  );

  function loadDirectoryAgain() {
    setDirectoryStatus("loading");
    setDirectoryReload((value) => value + 1);
  }

  function goToPage(nextPage: number) {
    setDirectoryStatus("loading");
    setPage(nextPage);
  }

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
    setClassmatesLoading(course.id);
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
    } finally {
      setClassmatesLoading(null);
    }
  }

  function signOut() {
    sessionStorage.removeItem(sessionKey);
    setToken("");
    setProfile(null);
    setError("");
    setNotice("");
    setEnrollment({ courses: [], totalCredits: 0 });
    setSelected([]);
    setCourses([]);
    setStudents(null);
    setClassmates(null);
    setClassmatesLoading(null);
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
          <span className="nav-mark" aria-hidden="true" /> Inscripción
        </a>
        <a className="nav-item" href="#estudiantes">
          <span className="nav-mark" aria-hidden="true" /> Directorio
        </a>
        <div className="user-block">
          <button
            className="user-trigger"
            type="button"
            aria-label="Abrir mi cuenta"
            onClick={() => setAccountOpen(true)}
          >
            <span className="avatar">{profile?.firstName.slice(0, 1)}</span>
            <span className="user-meta">
              <strong>
                {profile?.firstName} {profile?.lastName}
              </strong>
              <span>{profile?.email}</span>
            </span>
          </button>
          <button
            className="icon-button"
            type="button"
            title="Cerrar sesión"
            aria-label="Cerrar sesión"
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
          <span className="term-tag">INSCRIPCIÓN</span>
        </header>
        <div className="content">
          <section className="page-heading">
            <div>
              <p className="eyebrow">PORTAL DE ESTUDIANTES</p>
              <h1>Inscripción de materias</h1>
              <p className="muted">
                Elige las materias que vas a cursar y revisa sus créditos y docentes.
              </p>
            </div>
          </section>
          {(error || notice) && (
            <div
              className={`alert ${error ? "error" : "success"}`}
              role={error ? "alert" : "status"}
              aria-live="polite"
            >
              {error || notice}
              <button
                type="button"
                aria-label="Cerrar mensaje"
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
              <div className="summary-icon blue">
                <img src={graduateImage} alt="" />
              </div>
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
              <div className="summary-icon blue">Cr</div>
              <div>
                <span>Créditos seleccionados</span>
                <strong>
                  {selectedCourses.reduce((total, course) => total + course.credits, 0)}
                  <small> / 9 créditos</small>
                </strong>
              </div>
              <div className="summary-track">
                <i style={{ width: `${(selected.length / 3) * 100}%` }} />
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
                {courses.length} materias disponibles
              </span>
            </div>
            <p className="muted">
              Selecciona las materias que deseas cursar. Puedes cambiar tu
              elección antes de guardar.
            </p>
          </section>
          <div className="course-grid">
            {courses.map((course) => {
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
                  </div>
                  <h3>{course.name}</h3>
                  <div className="professor">
                    <span className="professor-avatar">
                      <img src={educatorImage} alt="" loading="lazy" />
                    </span>
                    <div>
                      <small>DOCENTE</small>
                      <span>{course.professorName}</span>
                    </div>
                  </div>
                  <div className="course-footer">
                    <span>{course.credits} créditos</span>
                    <button
                      type="button"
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
              type="button"
              className="primary"
              onClick={saveEnrollment}
              disabled={busy || !enrollmentChanged || professorConflict}
            >
              {busy
                ? "Guardando…"
                : selected.length === 0
                  ? "Retirar todas"
                  : "Guardar inscripción"}{" "}
              <span>→</span>
            </button>
          </section>
          {enrollment.courses.length > 0 && (
            <section className="my-courses">
              <div>
                <p className="eyebrow">MIS MATERIAS</p>
                <h2>Mis materias inscritas</h2>
                <p className="muted">
                  Consulta los nombres de los compañeros inscritos contigo.
                </p>
              </div>
              <div className="my-course-list">
                {enrollment.courses.map((course) => (
                  <button
                    key={course.id}
                    type="button"
                    disabled={classmatesLoading !== null}
                    onClick={() => showClassmates(course)}
                  >
                    <span>
                      <strong>{course.name}</strong>
                      <small>
                        {course.code} · {course.professorName}
                      </small>
                    </span>
                    <span className="view-names">
                      {classmatesLoading === course.id ? "Cargando…" : "Ver compañeros"}
                    </span>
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
                <h2 className="directory-title">
                  Directorio de estudiantes
                  <img src={directoryImage} alt="" loading="lazy" />
                </h2>
              </div>
              <span className="result-count">
                {directoryStatus === "ready" && students
                  ? `${students.totalItems} estudiantes`
                  : directoryStatus === "error"
                    ? "No disponible"
                    : "Cargando…"}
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
                {directoryStatus === "ready" && students
                  ? `Página ${students.page} de ${students.totalPages}`
                  : directoryStatus === "error"
                    ? "No se pudo cargar"
                    : "Consultando…"}
              </span>
            </div>
            <div className="table-scroll">
              <table>
                <thead>
                  <tr>
                    <th>ESTUDIANTE</th>
                    <th>MATERIAS INSCRITAS</th>
                  </tr>
                </thead>
                <tbody>
                  {directoryStatus === "ready" && students?.items.map((student, index) => (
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
                    </tr>
                  ))}
                  {directoryStatus === "loading" && (
                    <tr>
                      <td colSpan={2} className="empty-cell">
                        Cargando el directorio…
                      </td>
                    </tr>
                  )}
                  {directoryStatus === "error" && (
                    <tr>
                      <td colSpan={2} className="empty-cell">
                        No se pudo cargar el directorio. {" "}
                        <button
                          className="retry-button"
                          type="button"
                          onClick={loadDirectoryAgain}
                        >
                          Volver a intentar
                        </button>
                      </td>
                    </tr>
                  )}
                  {directoryStatus === "ready" && students?.items.length === 0 && (
                    <tr>
                      <td colSpan={2} className="empty-cell">
                        Todavía no hay registros para mostrar.
                      </td>
                    </tr>
                  )}
                </tbody>
              </table>
            </div>
            <div className="pagination">
              <span>
                {directoryStatus === "ready" && students
                  ? `Mostrando ${students.items.length} de ${students.totalItems} estudiantes`
                  : directoryStatus === "error"
                    ? "Directorio no disponible"
                    : "Consultando directorio…"}
              </span>
              <div>
                <button
                  type="button"
                  disabled={directoryStatus !== "ready" || page <= 1}
                  onClick={() => goToPage(page - 1)}
                >
                  ← Anterior
                </button>
                <button
                  type="button"
                  disabled={
                    directoryStatus !== "ready" ||
                    !students ||
                    page >= students.totalPages
                  }
                  onClick={() => goToPage(page + 1)}
                >
                  Siguiente →
                </button>
              </div>
            </div>
          </div>
          {classmates && (
            <div
              className="modal-backdrop"
              role="presentation"
              onClick={() => setClassmates(null)}
            >
              <section
                className="modal"
                role="dialog"
                aria-modal="true"
                aria-labelledby="classmates-title"
                onClick={(event) => event.stopPropagation()}
              >
                <button
                  className="modal-close"
                  type="button"
                  autoFocus
                  aria-label="Cerrar lista de compañeros"
                  onClick={() => setClassmates(null)}
                >
                  ×
                </button>
                <p className="eyebrow">COMPAÑEROS</p>
                <h2 id="classmates-title">{classmates.course.name}</h2>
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
          {accountOpen && profile && (
            <AccountDialog
              profile={profile}
              token={token}
              onClose={() => setAccountOpen(false)}
              onSaved={(updatedProfile) => {
                setProfile(updatedProfile);
                setAccountOpen(false);
                setNotice("Tus datos se actualizaron.");
              }}
              onDeleted={() => {
                setAccountOpen(false);
                signOut();
              }}
            />
          )}
          <footer className="page-footer">
            Portal académico <span>·</span> Inscripción de materias
          </footer>
        </div>
      </main>
    </div>
  );
}

type AccountDialogProps = {
  profile: StudentProfile;
  token: string;
  onClose: () => void;
  onSaved: (profile: StudentProfile) => void;
  onDeleted: () => void;
};

function AccountDialog({
  profile,
  token,
  onClose,
  onSaved,
  onDeleted,
}: AccountDialogProps) {
  const [firstName, setFirstName] = useState(profile.firstName);
  const [lastName, setLastName] = useState(profile.lastName);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [confirmDelete, setConfirmDelete] = useState(false);

  async function saveProfile(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setBusy(true);
    setError("");
    try {
      const updated = await apiRequest<StudentProfile>("/me", token, {
        method: "PUT",
        body: JSON.stringify({ firstName, lastName }),
      });
      onSaved(updated);
    } catch (reason) {
      setError(
        reason instanceof Error ? reason.message : "No se pudieron actualizar tus datos.",
      );
    } finally {
      setBusy(false);
    }
  }

  async function deleteAccount() {
    setBusy(true);
    setError("");
    try {
      await apiRequest<void>("/me", token, { method: "DELETE" });
      onDeleted();
    } catch (reason) {
      setError(
        reason instanceof Error ? reason.message : "No se pudo eliminar la cuenta.",
      );
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="modal-backdrop" role="presentation" onClick={onClose}>
      <section
        className="modal account-modal"
        role={confirmDelete ? "alertdialog" : "dialog"}
        aria-modal="true"
        aria-labelledby="account-title"
        onClick={(event) => event.stopPropagation()}
      >
        <button
          className="modal-close"
          type="button"
          autoFocus
          aria-label="Cerrar mi cuenta"
          onClick={onClose}
        >
          ×
        </button>
        {confirmDelete ? (
          <>
            <p className="eyebrow">ELIMINAR CUENTA</p>
            <h2 id="account-title">¿Quieres eliminar tu cuenta?</h2>
            <p className="muted">
              Se borrarán tu perfil y tus inscripciones. Esta acción no se puede deshacer.
            </p>
            {error && <p className="account-error" role="alert">{error}</p>}
            <div className="account-actions">
              <button
                className="secondary-button"
                type="button"
                disabled={busy}
                onClick={() => setConfirmDelete(false)}
              >
                Volver
              </button>
              <button
                className="danger-button"
                type="button"
                disabled={busy}
                onClick={deleteAccount}
              >
                {busy ? "Eliminando…" : "Eliminar cuenta"}
              </button>
            </div>
          </>
        ) : (
          <>
            <p className="eyebrow">MI CUENTA</p>
            <h2 id="account-title">Tus datos</h2>
            <p className="muted">Actualiza el nombre que aparece en tus inscripciones.</p>
            <p className="account-email">
              <span>Correo electrónico</span>
              <strong>{profile.email}</strong>
            </p>
            <form className="account-form" onSubmit={saveProfile}>
              <label>
                Nombre
                <input
                  autoComplete="given-name"
                  minLength={2}
                  maxLength={80}
                  pattern=".*\S.*"
                  required
                  value={firstName}
                  disabled={busy}
                  onChange={(event) => setFirstName(event.target.value)}
                />
              </label>
              <label>
                Apellido
                <input
                  autoComplete="family-name"
                  minLength={2}
                  maxLength={100}
                  pattern=".*\S.*"
                  required
                  value={lastName}
                  disabled={busy}
                  onChange={(event) => setLastName(event.target.value)}
                />
              </label>
              {error && <p className="account-error" role="alert">{error}</p>}
              <div className="account-actions">
                <button
                  className="secondary-button"
                  type="button"
                  disabled={busy}
                  onClick={onClose}
                >
                  Cancelar
                </button>
                <button className="primary" type="submit" disabled={busy}>
                  {busy ? "Guardando…" : "Guardar cambios"}
                </button>
              </div>
            </form>
            <div className="account-delete">
              <div>
                <strong>Eliminar cuenta</strong>
                <span>Se borrarán tus datos e inscripciones.</span>
              </div>
              <button
                className="danger-link"
                type="button"
                disabled={busy}
                onClick={() => {
                  setError("");
                  setConfirmDelete(true);
                }}
              >
                Eliminar
              </button>
            </div>
          </>
        )}
      </section>
    </div>
  );
}

export default App;
