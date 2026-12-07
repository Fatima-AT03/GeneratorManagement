import { apiFetch, requestError } from "../apiClient";

// from/to are "YYYY-MM" months (inclusive); ownerId only matters for admins.
export async function getReport({ from, to, ownerId } = {}) {
  const params = new URLSearchParams();

  if (from) params.set("from", `${from}-01`);
  if (to) params.set("to", `${to}-01`);
  if (ownerId) params.set("ownerId", String(ownerId));

  const query = params.toString();
  const res = await apiFetch(`/reports${query ? `?${query}` : ""}`);
  if (!res.ok) throw await requestError(res, "Failed to fetch report");
  return res.json();
}
