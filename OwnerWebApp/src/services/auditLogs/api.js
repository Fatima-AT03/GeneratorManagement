import { apiFetch } from "../apiClient";

export async function getAuditLogs({ before, limit = 100 } = {}) {
  const params = new URLSearchParams({ limit: String(limit) });

  if (before) {
    params.set("before", String(before));
  }

  const res = await apiFetch(`/audit-logs?${params}`);

  if (!res.ok) {
    throw new Error("Failed to fetch audit log");
  }

  return res.json();
}
