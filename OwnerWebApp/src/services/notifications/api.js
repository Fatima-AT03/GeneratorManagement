import { apiFetch, requestError } from "../apiClient";

export const UNREAD_CHANGED_EVENT = "notifications:unread-changed";

// Lets the navbar badge refresh right away instead of waiting for its next poll.
function announceUnreadChanged() {
  window.dispatchEvent(new Event(UNREAD_CHANGED_EVENT));
}

export async function getNotifications({
  category,
  unreadOnly = false,
  before,
  limit = 30,
} = {}) {
  const params = new URLSearchParams({ limit: String(limit) });

  if (category) params.set("category", category);
  if (unreadOnly) params.set("unreadOnly", "true");
  if (before) params.set("before", String(before));

  const res = await apiFetch(`/notifications?${params}`);
  if (!res.ok) throw await requestError(res, "Failed to fetch notifications");
  return res.json();
}

export async function getUnreadCount() {
  const res = await apiFetch("/notifications/unread-count");
  if (!res.ok) throw await requestError(res, "Failed to fetch unread count");
  return res.json();
}

export async function markRead(id) {
  const res = await apiFetch(`/notifications/${id}/read`, { method: "POST" });
  if (!res.ok) throw await requestError(res, "Failed to mark as read");
  announceUnreadChanged();
}

export async function markUnread(id) {
  const res = await apiFetch(`/notifications/${id}/unread`, { method: "POST" });
  if (!res.ok) throw await requestError(res, "Failed to mark as unread");
  announceUnreadChanged();
}

export async function markAllRead(category) {
  const query = category ? `?category=${encodeURIComponent(category)}` : "";
  const res = await apiFetch(`/notifications/read-all${query}`, {
    method: "POST",
  });
  if (!res.ok) throw await requestError(res, "Failed to mark all as read");
  announceUnreadChanged();
}

export async function dismissNotification(id) {
  const res = await apiFetch(`/notifications/${id}`, { method: "DELETE" });
  if (!res.ok) throw await requestError(res, "Failed to dismiss notification");
  announceUnreadChanged();
}

export async function dismissRead() {
  const res = await apiFetch("/notifications/read", { method: "DELETE" });
  if (!res.ok) throw await requestError(res, "Failed to clear notifications");
}
