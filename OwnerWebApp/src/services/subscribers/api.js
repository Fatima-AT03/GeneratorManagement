import { apiFetch, requestError } from "../apiClient";

export async function getSubscribers() {
  const res = await apiFetch("/subscribers");
  if (!res.ok) throw await requestError(res, "Failed to fetch subscribers");
  return res.json();
}

export async function createSubscriber(data) {
  const res = await apiFetch("/subscribers", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to create subscriber");
  return res.json();
}

export async function updateSubscriber(id, data) {
  const res = await apiFetch(`/subscribers/${id}`, {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to update subscriber");
  return res.json();
}

export async function deleteSubscriber(id) {
  const res = await apiFetch(`/subscribers/${id}`, { method: "DELETE" });
  if (!res.ok) throw await requestError(res, "Failed to delete subscriber");
}

export async function toggleSubscriberStatus(id, isActive) {
  const res = await apiFetch(`/subscribers/${id}/status`, {
    method: "PATCH",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ isActive }),
  });
  if (!res.ok) throw await requestError(res, "Failed to update status");
  return res.json();
}

export async function getBuildings() {
  const res = await apiFetch("/buildings");
  if (!res.ok) throw await requestError(res, "Failed to fetch buildings");
  return res.json();
}

export async function getBuildingOptions() {
  const res = await apiFetch("/buildings/options");
  if (!res.ok) throw await requestError(res, "Failed to fetch building options");
  return res.json();
}

export async function getBuildingById(id) {
  const res = await apiFetch(`/buildings/${id}`);
  if (!res.ok) throw await requestError(res, "Failed to fetch building");
  return res.json();
}

export async function createBuilding(data) {
  const res = await apiFetch("/buildings", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to create building");
  return res.json();
}

export async function updateBuilding(id, data) {
  const res = await apiFetch(`/buildings/${id}`, {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to update building");
  return res.json();
}

export async function deleteBuilding(id) {
  const res = await apiFetch(`/buildings/${id}`, { method: "DELETE" });
  if (!res.ok) throw await requestError(res, "Failed to delete building");
}

export async function toggleBuildingStatus(id, isActive) {
  const res = await apiFetch(`/buildings/${id}/status`, {
    method: "PATCH",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ isActive }),
  });
  if (!res.ok) throw await requestError(res, "Failed to update building status");
  return res.json();
}
