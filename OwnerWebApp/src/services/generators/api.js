import { apiFetch, requestError } from "../apiClient";

export async function getGenerators() {
  const res = await apiFetch("/generators");
  if (!res.ok) throw await requestError(res, "Failed to fetch generators");
  return res.json();
}

export async function getGeneratorOptions() {
  const res = await apiFetch("/generators/options");
  if (!res.ok) throw await requestError(res, "Failed to fetch generator options");
  return res.json();
}

export async function getGenerator(id) {
  const res = await apiFetch(`/generators/${id}`);
  if (!res.ok) throw await requestError(res, "Failed to fetch generator");
  return res.json();
}

export async function createGenerator(data) {
  const res = await apiFetch("/generators", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to create generator");
  return res.json();
}

export async function updateGenerator(id, data) {
  const res = await apiFetch(`/generators/${id}`, {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to update generator");
  return res.json();
}

export async function deleteGenerator(id) {
  const res = await apiFetch(`/generators/${id}`, { method: "DELETE" });
  if (!res.ok) throw await requestError(res, "Failed to delete generator");
}

export async function toggleGeneratorStatus(id, isActive) {
  const res = await apiFetch(`/generators/${id}/status`, {
    method: "PATCH",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ isActive }),
  });
  if (!res.ok) throw await requestError(res, "Failed to update generator status");
  return res.json();
}

export async function getFuelLogs(generatorId) {
  const res = await apiFetch(`/generators/${generatorId}/fuel-logs`);
  if (!res.ok) throw await requestError(res, "Failed to fetch fuel logs");
  return res.json();
}

export async function addFuelLog(generatorId, data) {
  const res = await apiFetch(`/generators/${generatorId}/fuel-logs`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to add fuel log");
  return res.json();
}

export async function getReadings(generatorId) {
  const res = await apiFetch(`/generators/${generatorId}/readings`);
  if (!res.ok) throw await requestError(res, "Failed to fetch readings");
  return res.json();
}

export async function addReading(generatorId, data) {
  const res = await apiFetch(`/generators/${generatorId}/readings`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to add reading");
  return res.json();
}
