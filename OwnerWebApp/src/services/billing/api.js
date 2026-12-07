import { apiFetch, requestError } from "../apiClient";

export async function getInvoices(params = {}) {
  const query = new URLSearchParams(params).toString();
  const res = await apiFetch(`/billing/invoices${query ? `?${query}` : ""}`);
  if (!res.ok) throw await requestError(res, "Failed to fetch invoices");
  return res.json();
}

export async function getInvoice(id) {
  const res = await apiFetch(`/billing/invoices/${id}`);
  if (!res.ok) throw await requestError(res, "Failed to fetch invoice");
  return res.json();
}

export async function createInvoice(data) {
  const res = await apiFetch("/billing/invoices", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to create invoice");
  return res.json();
}

export async function generateInvoices(data) {
  const res = await apiFetch("/billing/invoices/generate", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to generate invoices");
  return res.json();
}

export async function updateInvoice(id, data) {
  const res = await apiFetch(`/billing/invoices/${id}`, {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to update invoice");
  return res.json();
}

export async function voidInvoice(id) {
  const res = await apiFetch(`/billing/invoices/${id}/void`, { method: "POST" });
  if (!res.ok) throw await requestError(res, "Failed to void invoice");
  return res.json();
}

export async function deleteInvoice(id) {
  const res = await apiFetch(`/billing/invoices/${id}`, { method: "DELETE" });
  if (!res.ok) throw await requestError(res, "Failed to delete invoice");
}

export async function addPayment(invoiceId, data) {
  const res = await apiFetch(`/billing/invoices/${invoiceId}/payments`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data),
  });
  if (!res.ok) throw await requestError(res, "Failed to record payment");
  return res.json();
}

export async function removePayment(invoiceId, paymentId) {
  const res = await apiFetch(`/billing/invoices/${invoiceId}/payments/${paymentId}`, {
    method: "DELETE",
  });
  if (!res.ok) throw await requestError(res, "Failed to remove payment");
}

export async function getBillingSummary() {
  const res = await apiFetch("/billing/summary");
  if (!res.ok) throw await requestError(res, "Failed to fetch billing summary");
  return res.json();
}