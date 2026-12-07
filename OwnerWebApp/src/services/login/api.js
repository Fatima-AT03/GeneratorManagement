import { API_BASE_URL, CSRF_HEADERS, apiFetch } from "../apiClient";

export const login = async (email, password, rememberMe = false) => {
  const response = await fetch(`${API_BASE_URL}/Auth/login`, {
    method: "POST",
    credentials: "include",
    headers: {
      "Content-Type": "application/json",
      ...CSRF_HEADERS,
    },
    body: JSON.stringify({ email, password, rememberMe }),
  });

  const data = await response.json().catch(() => ({}));

  if (!response.ok) {
    const error = new Error(data.message || "Login failed");
    error.status = response.status;
    throw error;
  }

  return data;
};

// Always resolves, whether or not the email exists - the server says the same either way.
export async function requestPasswordReset(email) {
  const res = await fetch(`${API_BASE_URL}/Auth/forgot-password`, {
    method: "POST",
    credentials: "include",
    headers: {
      "Content-Type": "application/json",
      ...CSRF_HEADERS,
    },
    body: JSON.stringify({ email }),
  });

  if (!res.ok) {
    const data = await res.json().catch(() => ({}));
    const error = new Error(data.message || "Request failed");
    error.status = res.status;
    throw error;
  }
}

export async function changePassword(currentPassword, newPassword) {
  const res = await apiFetch("/Auth/change-password", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ currentPassword, newPassword }),
  });

  const data = await res.json().catch(() => null);

  if (!res.ok) {
    throw new Error(data?.message || "Failed to change password");
  }

  return data;
}

export async function updateProfile(fullName, phone) {
  const res = await apiFetch("/Auth/me", {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ fullName, phone }),
  });

  const data = await res.json().catch(() => null);

  if (!res.ok) {
    throw new Error(data?.message || "Failed to update profile");
  }

  return data;
}

export async function uploadAvatar(file) {
  const formData = new FormData();
  formData.append("file", file);

  const res = await apiFetch("/Auth/me/avatar", {
    method: "POST",
    body: formData,
  });

  const data = await res.json().catch(() => null);

  if (!res.ok) {
    throw new Error(data?.message || "Failed to upload photo");
  }

  return data;
}

export async function logout() {
  await fetch(`${API_BASE_URL}/Auth/logout`, {
    method: "POST",
    credentials: "include",
    headers: CSRF_HEADERS,
  }).catch(() => {});
}
