import { apiFetch, requestError } from "../apiClient";

export async function getUsers() {
  const res = await apiFetch("/users");
  if (!res.ok) throw await requestError(res, "Failed to fetch users");
  return res.json();
}

export async function getRoles() {
  const res = await apiFetch("/roles");
  if (!res.ok) throw await requestError(res, "Failed to fetch roles");
  return res.json();
}

export async function createUser(data) {
  const res = await apiFetch("/users", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to create user");
  return res.json();
}

export async function updateUser(id, data) {
  const res = await apiFetch(`/users/${id}`, {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to update user");
  return res.json();
}

export async function resetUserPassword(id) {
  const res = await apiFetch(`/users/${id}/reset-password`, { method: "POST" });
  if (!res.ok) throw await requestError(res, "Failed to reset password");
  return res.json();
}

export async function deleteUser(id) {
  const res = await apiFetch(`/users/${id}`, { method: "DELETE" });
  if (!res.ok) throw await requestError(res, "Failed to delete user");
}

export async function toggleUserStatus(id, isActive) {
  const res = await apiFetch(`/users/${id}/status`, {
    method: "PATCH",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ isActive }),
  });
  if (!res.ok) throw await requestError(res, "Failed to update user status");
  return res.json();
}
