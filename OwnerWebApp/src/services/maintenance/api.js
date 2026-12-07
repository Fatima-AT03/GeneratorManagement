import { apiFetch, requestError } from "../apiClient";

function query(params) {
  const search = new URLSearchParams();

  Object.entries(params).forEach(([key, value]) => {
    if (value !== null && value !== undefined && value !== "") {
      search.append(key, value);
    }
  });

  const text = search.toString();

  return text ? `?${text}` : "";
}

const json = {
  headers: { "Content-Type": "application/json" },
};

// ----------------------------------------------------------------- overview

export async function getOverview() {
  const res = await apiFetch("/maintenance/overview");
  if (!res.ok) throw await requestError(res, "Failed to fetch maintenance overview");
  return res.json();
}

export async function getGeneratorSummary(generatorId) {
  const res = await apiFetch(`/maintenance/generators/${generatorId}/summary`);
  if (!res.ok) throw await requestError(res, "Failed to fetch generator summary");
  return res.json();
}

export async function getGeneratorHistory(generatorId) {
  const res = await apiFetch(`/maintenance/generators/${generatorId}/history`);
  if (!res.ok) throw await requestError(res, "Failed to fetch maintenance history");
  return res.json();
}

// ---------------------------------------------------------------- schedules

export async function getSchedules(generatorId) {
  const res = await apiFetch(`/maintenance/schedules${query({ generatorId })}`);
  if (!res.ok) throw await requestError(res, "Failed to fetch maintenance schedules");
  return res.json();
}

export async function createSchedule(data) {
  const res = await apiFetch("/maintenance/schedules", {
    method: "POST",
    ...json,
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to create schedule");
  return res.json();
}

export async function updateSchedule(id, data) {
  const res = await apiFetch(`/maintenance/schedules/${id}`, {
    method: "PUT",
    ...json,
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to update schedule");
  return res.json();
}

export async function deleteSchedule(id) {
  const res = await apiFetch(`/maintenance/schedules/${id}`, { method: "DELETE" });
  if (!res.ok) throw await requestError(res, "Failed to delete schedule");
}

// ------------------------------------------------------------------ records

export async function getRecords(filters = {}) {
  const res = await apiFetch(`/maintenance/records${query(filters)}`);
  if (!res.ok) throw await requestError(res, "Failed to fetch maintenance jobs");
  return res.json();
}

export async function getRecord(id) {
  const res = await apiFetch(`/maintenance/records/${id}`);
  if (!res.ok) throw await requestError(res, "Failed to fetch maintenance job");
  return res.json();
}

export async function createRecord(data) {
  const res = await apiFetch("/maintenance/records", {
    method: "POST",
    ...json,
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to create maintenance job");
  return res.json();
}

export async function updateRecord(id, data) {
  const res = await apiFetch(`/maintenance/records/${id}`, {
    method: "PUT",
    ...json,
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to update maintenance job");
  return res.json();
}

export async function completeRecord(id, data) {
  const res = await apiFetch(`/maintenance/records/${id}/complete`, {
    method: "POST",
    ...json,
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to complete maintenance job");
  return res.json();
}

export async function assignTechnician(id, technicianUserId) {
  const res = await apiFetch(`/maintenance/records/${id}/technician`, {
    method: "PATCH",
    ...json,
    body: JSON.stringify({ technicianUserId }),
  });
  if (!res.ok) throw await requestError(res, "Failed to assign technician");
  return res.json();
}

export async function deleteRecord(id) {
  const res = await apiFetch(`/maintenance/records/${id}`, { method: "DELETE" });
  if (!res.ok) throw await requestError(res, "Failed to delete maintenance job");
}

// ---------------------------------------------------------------- documents

export async function uploadDocument(recordId, documentType, file) {
  const body = new FormData();

  body.append("documentType", documentType);
  body.append("file", file);

  // No Content-Type header here: the browser has to set the multipart boundary.
  const res = await apiFetch(`/maintenance/records/${recordId}/documents`, {
    method: "POST",
    body,
  });

  if (!res.ok) throw await requestError(res, "Failed to upload document");
  return res.json();
}

export async function deleteDocument(recordId, documentId) {
  const res = await apiFetch(
    `/maintenance/records/${recordId}/documents/${documentId}`,
    { method: "DELETE" },
  );
  if (!res.ok) throw await requestError(res, "Failed to delete document");
}

// ------------------------------------------------------------------- faults

export async function getFaults(filters = {}) {
  const res = await apiFetch(`/maintenance/faults${query(filters)}`);
  if (!res.ok) throw await requestError(res, "Failed to fetch faults");
  return res.json();
}

export async function createFault(data) {
  const res = await apiFetch("/maintenance/faults", {
    method: "POST",
    ...json,
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to report fault");
  return res.json();
}

export async function updateFaultStatus(id, status, notes) {
  const res = await apiFetch(`/maintenance/faults/${id}/status`, {
    method: "PATCH",
    ...json,
    body: JSON.stringify({ status, notes: notes || null }),
  });
  if (!res.ok) throw await requestError(res, "Failed to update fault status");
  return res.json();
}

export async function deleteFault(id) {
  const res = await apiFetch(`/maintenance/faults/${id}`, { method: "DELETE" });
  if (!res.ok) throw await requestError(res, "Failed to delete fault");
}

// -------------------------------------------------------------- technicians

export async function getTechnicians() {
  const res = await apiFetch("/maintenance/technicians");
  if (!res.ok) throw await requestError(res, "Failed to fetch technicians");
  return res.json();
}

// -------------------------------------------------------------------- costs

export async function getCostSummary(filters = {}) {
  const res = await apiFetch(`/maintenance/costs${query(filters)}`);
  if (!res.ok) throw await requestError(res, "Failed to fetch maintenance costs");
  return res.json();
}
