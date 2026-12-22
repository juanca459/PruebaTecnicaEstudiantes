import { useState } from "react";
import type { FormEvent } from "react";
import studentsImage from "../../assets/Estudiantes.webp";
import "./auth.css";
import type { AuthMode, Credentials, RegistrationDetails } from "./authApi";

type AuthScreenProps = {
  onAuthenticate: (
    mode: AuthMode,
    credentials: Credentials | RegistrationDetails,
  ) => Promise<void>;
};

export function AuthScreen({ onAuthenticate }: AuthScreenProps) {
  const [mode, setMode] = useState<AuthMode>("login");
  const [firstName, setFirstName] = useState("");
  const [lastName, setLastName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [passwordVisible, setPasswordVisible] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  const isRegistration = mode === "register";

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setBusy(true);
    setError("");

    const credentials: Credentials = {
      email: email.trim(),
      password,
    };

    try {
      if (isRegistration) {
        const registration: RegistrationDetails = {
          ...credentials,
          firstName: firstName.trim().replace(/\s+/g, " "),
          lastName: lastName.trim().replace(/\s+/g, " "),
        };
        await onAuthenticate(mode, registration);
      } else {
        await onAuthenticate(mode, credentials);
      }
    } catch (reason) {
      setError(
        reason instanceof Error
          ? reason.message
          : "No pudimos validar tus datos. Inténtalo de nuevo.",
      );
    } finally {
      setBusy(false);
    }
  }

  function changeMode(nextMode: AuthMode) {
    setMode(nextMode);
    setPassword("");
    setPasswordVisible(false);
    setError("");
  }

  return (
    <main className="auth-screen">
      <section className="auth-story" aria-label="Portal académico">
        <img
          className="auth-story-image"
          src={studentsImage}
          alt="Estudiantes conversando en el campus"
          fetchPriority="high"
        />
        <a className="auth-brand" href="#inicio" aria-label="Portal académico">
          <span className="auth-brand-mark" aria-hidden="true">
            <BookIcon />
          </span>
          <span className="auth-brand-name">
            Portal <strong>académico</strong>
          </span>
        </a>

        <div className="auth-story-copy">
          <p className="auth-overline">PORTAL DE ESTUDIANTES</p>
          <h1>
            Inscribe tus materias
            <br />
            con claridad.
          </h1>
          <p className="auth-story-description">
            Encuentra la información de tus cursos y gestiona tu inscripción
            desde un solo lugar.
          </p>

          <ul className="auth-benefits">
            <li>Consulta las materias y sus docentes</li>
            <li>Organiza hasta tres materias</li>
            <li>Revisa tu inscripción y compañeros</li>
          </ul>
        </div>

        <p className="auth-story-footer">Acceso al sistema de inscripción académica</p>
        <div className="auth-decoration" aria-hidden="true" />
      </section>

      <section className="auth-content" id="inicio">
        <div className="auth-form-shell">
          <div className="auth-mobile-brand">
            <span className="auth-brand-mark" aria-hidden="true">
              <BookIcon />
            </span>
            <span className="auth-brand-name">
              Portal <strong>académico</strong>
            </span>
          </div>

          <p className="auth-form-overline">
            {isRegistration ? "REGISTRO" : "ACCESO"}
          </p>
          <h2>{isRegistration ? "Crear una cuenta" : "Iniciar sesión"}</h2>
          <p className="auth-form-description">
            {isRegistration
              ? "Completa tus datos para crear tu acceso al sistema."
              : "Ingresa tu correo y contraseña para continuar."}
          </p>

          <form
            className="auth-credentials-form"
            onSubmit={handleSubmit}
            aria-busy={busy}
          >
            {isRegistration && (
              <div className="auth-name-fields">
                <label className="auth-field" htmlFor="firstName">
                  <span>Nombre</span>
                  <input
                    id="firstName"
                    name="firstName"
                    type="text"
                    autoComplete="given-name"
                    value={firstName}
                    onChange={(event) => setFirstName(event.target.value)}
                    placeholder="Tu nombre"
                    minLength={2}
                    maxLength={80}
                    pattern=".*\S.*"
                    required
                    disabled={busy}
                  />
                </label>
                <label className="auth-field" htmlFor="lastName">
                  <span>Apellido</span>
                  <input
                    id="lastName"
                    name="lastName"
                    type="text"
                    autoComplete="family-name"
                    value={lastName}
                    onChange={(event) => setLastName(event.target.value)}
                    placeholder="Tu apellido"
                    minLength={2}
                    maxLength={100}
                    pattern=".*\S.*"
                    required
                    disabled={busy}
                  />
                </label>
              </div>
            )}

            <label className="auth-field" htmlFor="email">
              <span>Correo electrónico</span>
              <span className="auth-input-wrap">
                <MailIcon />
                <input
                  id="email"
                  name="email"
                  type="email"
                  autoComplete="email"
                  value={email}
                  onChange={(event) => setEmail(event.target.value)}
                  placeholder="nombre@correo.com"
                  maxLength={180}
                  required
                  disabled={busy}
                />
              </span>
            </label>

            <label className="auth-field" htmlFor="password">
              <span>Contraseña</span>
              <span className="auth-input-wrap">
                <LockIcon />
                <input
                  id="password"
                  name="password"
                  type={passwordVisible ? "text" : "password"}
                  autoComplete={
                    isRegistration ? "new-password" : "current-password"
                  }
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                  placeholder={
                    isRegistration ? "Al menos 12 caracteres" : "Tu contraseña"
                  }
                  minLength={isRegistration ? 12 : 1}
                  maxLength={128}
                  required
                  disabled={busy}
                  aria-describedby={
                    isRegistration ? "password-hint" : undefined
                  }
                />
                <button
                  className="password-toggle"
                  type="button"
                  onClick={() => setPasswordVisible((visible) => !visible)}
                  aria-label={
                    passwordVisible
                      ? "Ocultar contraseña"
                      : "Mostrar contraseña"
                  }
                  aria-pressed={passwordVisible}
                  disabled={busy}
                >
                  {passwordVisible ? <EyeOffIcon /> : <EyeIcon />}
                </button>
              </span>
              {isRegistration && (
                <small className="auth-field-hint" id="password-hint">
                  Usa 12 caracteres o más.
                </small>
              )}
            </label>

            {error && (
              <div className="auth-error" role="alert" aria-live="polite">
                <span aria-hidden="true">!</span>
                <p>{error}</p>
              </div>
            )}

            <button className="auth-submit" type="submit" disabled={busy}>
              {busy ? (
                <>
                  <span className="auth-spinner" aria-hidden="true" />
                  {isRegistration ? "Creando cuenta…" : "Verificando…"}
                </>
              ) : (
                <>
                  {isRegistration ? "Crear cuenta" : "Iniciar sesión"}
                  <ArrowIcon />
                </>
              )}
            </button>
          </form>

          <p className="auth-mode-switch">
            {isRegistration
              ? "¿Ya tienes una cuenta?"
            : "¿Aún no tienes una cuenta?"}
            <button
              type="button"
              onClick={() => changeMode(isRegistration ? "login" : "register")}
              disabled={busy}
            >
              {isRegistration ? "Iniciar sesión" : "Crear una cuenta"}
            </button>
          </p>

          <p className="auth-security-note">
            <LockIcon /> Tus datos de acceso se almacenan de forma protegida.
          </p>
        </div>

        <footer className="auth-content-footer">
          <span>Portal académico</span>
          <span>Si tienes problemas para ingresar, contacta a tu institución.</span>
        </footer>
      </section>
    </main>
  );
}

function BookIcon() {
  return (
    <svg viewBox="0 0 24 24" fill="none" aria-hidden="true">
      <path
        d="M4.75 5.75A2.75 2.75 0 0 1 7.5 3h11.75v16H7.5a2.75 2.75 0 0 0-2.75 2.75V5.75Z"
        stroke="currentColor"
        strokeWidth="1.7"
        strokeLinejoin="round"
      />
      <path
        d="M4.75 18.5A2.75 2.75 0 0 1 7.5 15.75h11.75M9 7h6.5M9 10h4.5"
        stroke="currentColor"
        strokeWidth="1.7"
        strokeLinecap="round"
      />
    </svg>
  );
}

function MailIcon() {
  return (
    <svg viewBox="0 0 24 24" fill="none" aria-hidden="true">
      <rect
        x="3.5"
        y="5"
        width="17"
        height="14"
        rx="2.5"
        stroke="currentColor"
        strokeWidth="1.7"
      />
      <path
        d="m5 7 7 5.5L19 7"
        stroke="currentColor"
        strokeWidth="1.7"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function LockIcon() {
  return (
    <svg viewBox="0 0 24 24" fill="none" aria-hidden="true">
      <rect
        x="4.5"
        y="10"
        width="15"
        height="11"
        rx="2.5"
        stroke="currentColor"
        strokeWidth="1.7"
      />
      <path
        d="M8 10V7a4 4 0 0 1 8 0v3m-4 4v3"
        stroke="currentColor"
        strokeWidth="1.7"
        strokeLinecap="round"
      />
    </svg>
  );
}

function EyeIcon() {
  return (
    <svg viewBox="0 0 24 24" fill="none" aria-hidden="true">
      <path
        d="M2.75 12s3.1-6.25 9.25-6.25S21.25 12 21.25 12 18.15 18.25 12 18.25 2.75 12 2.75 12Z"
        stroke="currentColor"
        strokeWidth="1.7"
      />
      <circle cx="12" cy="12" r="2.5" stroke="currentColor" strokeWidth="1.7" />
    </svg>
  );
}

function EyeOffIcon() {
  return (
    <svg viewBox="0 0 24 24" fill="none" aria-hidden="true">
      <path
        d="m3 3 18 18M10.6 10.6a2 2 0 0 0 2.8 2.8"
        stroke="currentColor"
        strokeWidth="1.7"
        strokeLinecap="round"
      />
      <path
        d="M9.9 5.9A9.8 9.8 0 0 1 12 5.7c6.15 0 9.25 6.3 9.25 6.3a15.4 15.4 0 0 1-3.1 3.9M6.2 6.3C3.9 8 2.75 12 2.75 12S5.85 18.3 12 18.3c.95 0 1.85-.18 2.65-.5"
        stroke="currentColor"
        strokeWidth="1.7"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function ArrowIcon() {
  return (
    <svg viewBox="0 0 24 24" fill="none" aria-hidden="true">
      <path
        d="M4.5 12h14m-5.5-5.5L18.5 12 13 17.5"
        stroke="currentColor"
        strokeWidth="1.8"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}
