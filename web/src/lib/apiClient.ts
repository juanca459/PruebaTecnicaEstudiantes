export class ApiError extends Error {
  public readonly status: number;

  constructor(message: string, status: number) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
}

type ProblemResponse = {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
};

function getProblemMessage(
  problem: ProblemResponse | null,
): string | undefined {
  if (!problem) return undefined;

  const validationMessage = problem.errors
    ? Object.values(problem.errors).flat().find(Boolean)
    : undefined;

  return problem.detail ?? validationMessage ?? problem.title;
}

export async function apiRequest<T>(
  path: string,
  token?: string,
  init: RequestInit = {},
): Promise<T> {
  let response: Response;

  try {
    const headers = new Headers(init.headers);
    headers.set("Accept", "application/json");
    if (init.body && !headers.has("Content-Type")) {
      headers.set("Content-Type", "application/json");
    }
    if (token) headers.set("Authorization", `Bearer ${token}`);

    response = await fetch(`/api${path}`, {
      ...init,
      headers,
    });
  } catch {
    throw new ApiError(
      "No se pudo conectar con el servicio. Comprueba que la API esté iniciada e inténtalo de nuevo.",
      0,
    );
  }

  if (!response.ok) {
    const problem = (await response
      .json()
      .catch(() => null)) as ProblemResponse | null;
    throw new ApiError(
      getProblemMessage(problem) ??
        "No se pudo completar la solicitud. Inténtalo de nuevo.",
      response.status,
    );
  }

  if (response.status === 204) return undefined as T;
  return (await response.json()) as T;
}
