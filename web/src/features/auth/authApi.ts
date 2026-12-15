import { apiRequest } from "../../lib/apiClient";
import type { AuthResponse } from "../../types/api";

export type AuthMode = "login" | "register";

export type Credentials = {
  email: string;
  password: string;
};

export type RegistrationDetails = Credentials & {
  firstName: string;
  lastName: string;
};

export async function authenticate(
  mode: AuthMode,
  payload: Credentials | RegistrationDetails,
): Promise<AuthResponse> {
  const endpoint = mode === "register" ? "/auth/register" : "/auth/login";

  return apiRequest<AuthResponse>(endpoint, undefined, {
    method: "POST",
    body: JSON.stringify(payload),
  });
}
