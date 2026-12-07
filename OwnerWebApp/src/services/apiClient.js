export const API_BASE_URL =
  import.meta.env.VITE_API_URL || "http://localhost:5260/api";

export const ASSET_BASE_URL = API_BASE_URL.replace(/\/api\/?$/, "");

export const CSRF_HEADERS = { "X-Requested-With": "GenPro" };

// Lives in sessionStorage, so a new browser session (not just a new tab) starts without it.
const BROWSER_SESSION_KEY = "browserSession";

const SESSION_KEYS = [
  "signedIn",
  "roleId",
  "fullName",
  "email",
  "phone",
  "avatarUrl",
  "role",
  "rememberMe",
  "mustChangePassword",
];

export function avatarSrc(avatarUrl) {
  return avatarUrl ? `${ASSET_BASE_URL}${avatarUrl}` : null;
}

// The one place that decides "is this user an admin" - role name, not roleId, since the name
// is stable while ids are just whatever the Roles table happens to seed.
export function isAdmin() {
  return localStorage.getItem("role") === "Admin";
}

export function saveSession(data) {
  localStorage.setItem("signedIn", "true");
  localStorage.setItem("roleId", String(data.roleId));
  localStorage.setItem("fullName", data.fullName ?? "");
  localStorage.setItem("email", data.email ?? "");
  localStorage.setItem("phone", data.phone ?? "");
  localStorage.setItem("role", data.role ?? "");

  if (data.avatarUrl) {
    localStorage.setItem("avatarUrl", data.avatarUrl);
  } else {
    localStorage.removeItem("avatarUrl");
  }

  if (data.mustChangePassword) {
    localStorage.setItem("mustChangePassword", "true");
  } else {
    localStorage.removeItem("mustChangePassword");
  }

  // The server decides the session's length; this only mirrors it so the app can
  // forget a non-remembered sign-in once the browser is closed.
  if (data.rememberMe) {
    localStorage.setItem("rememberMe", "true");
  } else {
    localStorage.removeItem("rememberMe");
  }

  sessionStorage.setItem(BROWSER_SESSION_KEY, "true");
}

export function clearSession() {
  SESSION_KEYS.forEach((key) => localStorage.removeItem(key));
}

/**
 * Run once at start-up. Without "Remember me" the auth cookie is a session cookie and is
 * already gone after the browser restarts, so drop the stored details too instead of
 * showing a signed-in shell that every request would then bounce to the login page.
 */
export function restoreSession() {
  const remembered = localStorage.getItem("rememberMe") === "true";
  const sameBrowserSession = sessionStorage.getItem(BROWSER_SESSION_KEY) === "true";

  if (!remembered && !sameBrowserSession) {
    clearSession();
  }

  sessionStorage.setItem(BROWSER_SESSION_KEY, "true");
}

export async function apiFetch(path, options = {}) {
  const res = await fetch(`${API_BASE_URL}${path}`, {
    ...options,
    credentials: "include",
    headers: {
      ...options.headers,
      ...CSRF_HEADERS,
    },
  });

  if (res.status === 401) {
    clearSession();
    window.location.href = "/login";
    throw new Error("Session expired. Please log in again.");
  }

  return res;
}

export async function requestError(res, fallback) {
  let serverMessage = null;

  if (res.status === 400) {
    const body = await res.json().catch(() => null);

    if (typeof body?.message === "string") {
      serverMessage = body.message;
    }
  }

  const error = new Error(serverMessage || fallback);
  error.serverMessage = serverMessage;

  return error;
}
