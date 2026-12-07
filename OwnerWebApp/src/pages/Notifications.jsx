import { useCallback, useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import Navbar from "../components/Navbar";
import { useLanguage } from "../context/useLanguage";
import { isAdmin } from "../services/apiClient";
import {
  dismissNotification,
  dismissRead,
  getNotifications,
  getUnreadCount,
  markAllRead,
  markRead,
  markUnread,
  UNREAD_CHANGED_EVENT,
} from "../services/notifications/api";
import "../styles/users.css";
import "../styles/notifications.css";

const PAGE_SIZE = 30;

const OWNER_CATEGORIES = ["billing", "subscribers", "maintenance"];
const ADMIN_CATEGORIES = ["security", "users", "buildings", "billing"];

const CATEGORY_ICONS = {
  billing: "▤",
  subscribers: "♙",
  maintenance: "⚙",
  security: "⛨",
  users: "☺",
  buildings: "▦",
};

function categoryOf(type) {
  return type.split(".")[0];
}

function formatMoney(value) {
  return value == null
    ? "—"
    : Number(value).toLocaleString(undefined, {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2,
      });
}

function formatAmps(value) {
  return Number(value ?? 0).toLocaleString(undefined, {
    maximumFractionDigits: 2,
  });
}

function makeFormatters(t, language) {
  const period = (value) =>
    value
      ? new Intl.DateTimeFormat(language, {
          month: "long",
          year: "numeric",
          timeZone: "UTC",
        }).format(new Date(`${value}-01T00:00:00Z`))
      : "—";

  const day = (value) =>
    value
      ? new Intl.DateTimeFormat(language, {
          dateStyle: "medium",
          timeZone: "UTC",
        }).format(new Date(`${value}T00:00:00Z`))
      : "—";

  const role = (value) => {
    if (!value) return "—";
    const key = `notifications.roles.${value}`;
    const label = t(key);
    return label === key ? value : label;
  };

  const allocation = (amps, generator) =>
    generator
      ? t("notifications.allocation", { amps: formatAmps(amps), generator })
      : t("notifications.noAllocation");

  return { period, day, role, allocation };
}

// Picks the translation variant and fills its placeholders for each notification type.
// Keys live under notifications.types.<category>.<name> in translations.js.
function renderParts(notification, t, f) {
  const d = notification.data || {};
  const actor = d.actor || t("notifications.someone");

  switch (notification.type) {
    case "billing.payment_received":
      return {
        variant: d.fullyPaid ? "Full" : "Partial",
        vars: {
          subscriber: d.subscriberName,
          amount: formatMoney(d.amount),
          method: t(`billing.method${d.method}`),
          period: f.period(d.period),
          remaining: formatMoney(d.remaining),
          total: formatMoney(d.invoiceAmount),
        },
      };

    case "billing.invoice_overdue":
      return {
        variant: d.partiallyPaid ? "Partial" : "",
        vars: {
          subscriber: d.subscriberName,
          period: f.period(d.period),
          dueDate: f.day(d.dueDate),
          days: d.daysOverdue,
          paid: formatMoney(d.amountPaid),
          remaining: formatMoney(d.remaining),
        },
      };

    case "billing.generation_completed":
      return {
        variant: d.unbillableCount > 0 ? "Unbillable" : "",
        vars: {
          period: f.period(d.period),
          created: d.created,
          total: formatMoney(d.total),
          alreadyInvoiced: d.alreadyInvoiced,
          unbillable: d.unbillableCount,
        },
        suffix: d.byAdmin ? t("notifications.ranByAdmin") : "",
      };

    case "billing.generation_failed":
      return {
        variant: d.mode === "single" ? "Single" : "",
        vars: {
          owner: d.ownerName || `#${d.ownerId}`,
          period: f.period(d.period),
          subscriber: d.subscriberName,
          reason:
            d.reason === "ConcurrentDuplicate"
              ? t("notifications.reasons.ConcurrentDuplicate")
              : t("notifications.reasons.unexpected", { error: d.reason }),
        },
      };

    case "subscribers.added":
      return {
        vars: {
          subscriber: d.subscriberName,
          building: d.buildingName || t("notifications.noBuilding"),
          allocation: f.allocation(d.amps, d.generatorName),
        },
      };

    case "subscribers.allocation_changed":
      return {
        vars: {
          subscriber: d.subscriberName,
          from: f.allocation(d.fromAmps, d.fromGenerator),
          to: f.allocation(d.toAmps, d.toGenerator),
        },
      };

    case "maintenance.due_soon":
    case "maintenance.overdue": {
      const overdue = notification.type === "maintenance.overdue";
      const parts = [];

      if (d.daysUntilDue != null) {
        parts.push(
          t(`notifications.${overdue ? "daysLate" : "daysLeft"}`, {
            count: Math.abs(d.daysUntilDue),
          }),
        );
      }

      if (d.hoursUntilDue != null) {
        parts.push(
          t(`notifications.${overdue ? "hoursLate" : "hoursLeft"}`, {
            count: formatAmps(Math.abs(d.hoursUntilDue)),
          }),
        );
      }

      return {
        vars: {
          task: t(`maintenance.types.${d.maintenanceType}`),
          generator: d.generatorName,
          when: parts.join(" · ") || "—",
        },
      };
    }

    case "security.lockout":
      return {
        variant: d.allIps ? "AllIps" : "",
        vars: {
          account: d.account || `#${notification.targetId}`,
          scope: t(`notifications.scopes.${d.scope}`),
          minutes: d.minutes,
          ip: d.clientIp || "—",
        },
      };

    case "security.activation_delivery_failed":
      return {
        vars: {
          subscriber: d.subscriberName,
          phone: d.phone,
          trigger: t(`notifications.triggers.${d.trigger}`),
        },
      };

    case "security.password_reset_requested":
      return {
        vars: {
          user: d.userName,
          email: d.email,
          role: f.role(d.role),
        },
      };

    case "users.password_reset":
      return {
        vars: {
          actor,
          user: d.userName,
          email: d.email,
        },
      };

    case "users.password_change_pending":
      return {
        vars: {
          user: d.userName,
          email: d.email,
          role: f.role(d.role),
          days: d.days,
        },
      };

    case "users.created":
    case "users.deleted":
      return {
        vars: {
          actor,
          user: d.userName || t("notifications.unknownUser"),
          email: d.email || "—",
          role: f.role(d.role),
        },
      };

    case "users.role_changed":
      return {
        vars: {
          actor,
          user: d.userName,
          from: f.role(d.fromRole),
          to: f.role(d.toRole),
        },
      };

    case "users.status_changed":
      return {
        variant: d.isActive ? "Activated" : "Deactivated",
        vars: { actor, user: d.userName, email: d.email },
      };

    case "buildings.created":
    case "buildings.updated":
    case "buildings.deleted":
      return {
        vars: {
          actor,
          building: d.buildingName || t("notifications.unknownBuilding"),
        },
      };

    case "buildings.status_changed":
      return {
        variant: d.isActive ? "Activated" : "Deactivated",
        vars: {
          actor,
          building: d.buildingName,
          count: d.activeSubscribers ?? 0,
        },
      };

    default:
      return null;
  }
}

function describe(notification, t, f) {
  const parts = renderParts(notification, t, f);
  const base = `notifications.types.${notification.type}`;

  if (!parts) {
    return { title: notification.type, body: "" };
  }

  const variant = parts.variant || "";

  // A variant may override the title, the body, or both; fall back to the plain keys.
  const pick = (name) => {
    const specific = t(`${base}.${name}${variant}`, parts.vars);
    return variant && specific !== `${base}.${name}${variant}`
      ? specific
      : t(`${base}.${name}`, parts.vars);
  };

  const body = pick("body");

  return {
    title: pick("title"),
    body: parts.suffix ? `${body} ${parts.suffix}` : body,
  };
}

// Where clicking a notification takes the user. Admins can't open owner-only pages,
// so their billing alerts go to the owner's subscribers instead.
function linkFor(notification, isAdmin) {
  const d = notification.data || {};

  switch (categoryOf(notification.type)) {
    case "billing":
      return isAdmin
        ? { to: "/subscribers", state: { ownerId: d.ownerId } }
        : { to: "/billing" };
    case "subscribers":
      return { to: "/subscribers" };
    case "maintenance":
      return { to: "/maintenance" };
    case "security":
      if (notification.type === "security.lockout") return { to: "/audit-log" };
      // A reset request is acted on from the Users page.
      if (notification.type === "security.password_reset_requested") {
        return { to: "/users" };
      }
      return { to: "/subscribers", state: { ownerId: d.ownerId } };
    case "users":
      return { to: "/users" };
    case "buildings":
      return { to: "/subscribers" };
    default:
      return null;
  }
}

function startOfDay(date) {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate());
}

function groupByDay(items, t, language) {
  const today = startOfDay(new Date()).getTime();
  const dayMs = 24 * 60 * 60 * 1000;
  const groups = [];

  for (const item of items) {
    const day = startOfDay(new Date(item.createdAt)).getTime();

    let label;

    if (day === today) label = t("notifications.today");
    else if (day === today - dayMs) label = t("notifications.yesterday");
    else
      label = new Intl.DateTimeFormat(language, {
        weekday: "long",
        day: "numeric",
        month: "long",
        year: "numeric",
      }).format(new Date(day));

    const last = groups[groups.length - 1];

    if (last?.day === day) last.items.push(item);
    else groups.push({ day, label, items: [item] });
  }

  return groups;
}

function relativeTime(value, language) {
  const seconds = Math.round((new Date(value).getTime() - Date.now()) / 1000);
  const format = new Intl.RelativeTimeFormat(language, { numeric: "auto" });
  const abs = Math.abs(seconds);

  if (abs < 60) return format.format(0, "second");
  if (abs < 3600) return format.format(Math.round(seconds / 60), "minute");
  if (abs < 86400) return format.format(Math.round(seconds / 3600), "hour");
  if (abs < 86400 * 7) return format.format(Math.round(seconds / 86400), "day");

  return new Intl.DateTimeFormat(language, {
    dateStyle: "medium",
    timeStyle: "short",
  }).format(new Date(value));
}

function Notifications() {
  const { t, language } = useLanguage();
  const navigate = useNavigate();
  const admin = isAdmin();
  const categories = admin ? ADMIN_CATEGORIES : OWNER_CATEGORIES;

  const [items, setItems] = useState([]);
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [category, setCategory] = useState("");
  const [counts, setCounts] = useState({ total: 0, categories: {} });
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [hasMore, setHasMore] = useState(false);
  const [error, setError] = useState("");
  const [expanded, setExpanded] = useState(() => new Set());
  const [reloadKey, setReloadKey] = useState(0);

  const f = makeFormatters(t, language);

  const refreshCounts = useCallback(() => {
    getUnreadCount()
      .then(setCounts)
      .catch((err) => console.error("Failed to load unread count:", err));
  }, []);

  useEffect(() => {
    let cancelled = false;

    getNotifications({
      category: category || undefined,
      unreadOnly,
      limit: PAGE_SIZE,
    })
      .then((data) => {
        if (cancelled) return;
        setItems(data);
        setHasMore(data.length === PAGE_SIZE);
      })
      .catch((err) => {
        console.error("Failed to load notifications:", err);
        if (!cancelled) setError(t("notifications.loadError"));
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
    // t changes identity every render; the language itself doesn't change what's fetched.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [category, unreadOnly, reloadKey]);

  useEffect(() => {
    refreshCounts();

    window.addEventListener(UNREAD_CHANGED_EVENT, refreshCounts);

    return () => window.removeEventListener(UNREAD_CHANGED_EVENT, refreshCounts);
  }, [refreshCounts]);

  // Every change to what's listed goes through here, so the effect only has to fetch.
  const reloadWith = (change) => {
    setLoading(true);
    setError("");
    change();
  };

  const showUnreadOnly = (value) => {
    if (value !== unreadOnly) reloadWith(() => setUnreadOnly(value));
  };

  const showCategory = (value) => {
    if (value !== category) reloadWith(() => setCategory(value));
  };

  const reload = () => reloadWith(() => setReloadKey((key) => key + 1));

  const loadMore = async () => {
    setLoadingMore(true);

    try {
      const data = await getNotifications({
        category: category || undefined,
        unreadOnly,
        before: items[items.length - 1].id,
        limit: PAGE_SIZE,
      });

      setItems((prev) => [...prev, ...data]);
      setHasMore(data.length === PAGE_SIZE);
    } catch (err) {
      console.error("Failed to load older notifications:", err);
      setError(t("notifications.loadError"));
    } finally {
      setLoadingMore(false);
    }
  };

  const setRead = (id, readAt) =>
    setItems((prev) => prev.map((n) => (n.id === id ? { ...n, readAt } : n)));

  const run = async (action) => {
    setError("");

    try {
      await action();
    } catch (err) {
      console.error(err);
      reload();
      setError(t("notifications.actionError"));
    }
  };

  const handleToggleRead = (notification) =>
    run(async () => {
      if (notification.readAt) {
        setRead(notification.id, null);
        await markUnread(notification.id);
      } else {
        setRead(notification.id, new Date().toISOString());
        await markRead(notification.id);
      }
    });

  const handleDismiss = (notification) =>
    run(async () => {
      setItems((prev) => prev.filter((n) => n.id !== notification.id));
      await dismissNotification(notification.id);
    });

  const handleOpen = (notification) => {
    const link = linkFor(notification, admin);

    if (!notification.readAt) {
      setRead(notification.id, new Date().toISOString());
      markRead(notification.id).catch((err) => console.error(err));
    }

    if (link) navigate(link.to, { state: link.state });
  };

  const handleMarkAll = () =>
    run(async () => {
      const now = new Date().toISOString();
      setItems((prev) => prev.map((n) => ({ ...n, readAt: n.readAt ?? now })));
      await markAllRead(category || undefined);
    });

  const handleClearRead = () =>
    run(async () => {
      setItems((prev) => prev.filter((n) => !n.readAt));
      await dismissRead();
    });

  const toggleExpanded = (id) =>
    setExpanded((prev) => {
      const next = new Set(prev);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });

  const unreadInView = category
    ? counts.categories?.[category] ?? 0
    : counts.total ?? 0;

  const hasRead = items.some((n) => n.readAt);
  const groups = groupByDay(items, t, language);

  return (
    <div className="users-layout">
      <Navbar />

      <main className="users-page notifications-page">
        <div className="users-header notifications-header">
          <div>
            <h2>{t("notifications.title")}</h2>
            <p>
              {t(
                admin
                  ? "notifications.subtitleAdmin"
                  : "notifications.subtitleOwner",
              )}
            </p>
          </div>

          <div className="notifications-header-actions">
            <button
              type="button"
              className="secondary-button"
              onClick={() => {
                reload();
                refreshCounts();
              }}
            >
              {t("notifications.refresh")}
            </button>

            <button
              type="button"
              className="secondary-button"
              onClick={handleClearRead}
              disabled={!hasRead}
            >
              {t("notifications.clearRead")}
            </button>

            <button
              type="button"
              className="primary-button"
              onClick={handleMarkAll}
              disabled={unreadInView === 0}
            >
              {t("notifications.markAllRead")}
            </button>
          </div>
        </div>

        <div className="notifications-toolbar">
          <div
            className="notifications-segment"
            role="tablist"
            aria-label={t("notifications.show")}
          >
            <button
              type="button"
              role="tab"
              aria-selected={!unreadOnly}
              className={!unreadOnly ? "active" : ""}
              onClick={() => showUnreadOnly(false)}
            >
              {t("notifications.all")}
            </button>

            <button
              type="button"
              role="tab"
              aria-selected={unreadOnly}
              className={unreadOnly ? "active" : ""}
              onClick={() => showUnreadOnly(true)}
            >
              {t("notifications.unread")}
              {counts.total > 0 && (
                <span className="notifications-count">{counts.total}</span>
              )}
            </button>
          </div>

          <div className="notifications-chips">
            {["", ...categories].map((key) => {
              const unread = key
                ? counts.categories?.[key] ?? 0
                : counts.total ?? 0;

              return (
                <button
                  key={key || "all"}
                  type="button"
                  className={`notifications-chip ${category === key ? "active" : ""}`}
                  aria-pressed={category === key}
                  onClick={() => showCategory(key)}
                >
                  {key && (
                    <span className="notifications-chip-icon" aria-hidden="true">
                      {CATEGORY_ICONS[key]}
                    </span>
                  )}
                  {t(`notifications.categories.${key || "all"}`)}
                  {unread > 0 && (
                    <span className="notifications-chip-count">{unread}</span>
                  )}
                </button>
              );
            })}
          </div>
        </div>

        {error && <div className="users-error">{error}</div>}

        {loading ? (
          <div className="notifications-empty">{t("notifications.loading")}</div>
        ) : items.length === 0 && error ? null : items.length === 0 ? (
          <div className="notifications-empty">
            <div className="notifications-empty-icon" aria-hidden="true">
              ♢
            </div>
            <strong>
              {t(
                unreadOnly
                  ? "notifications.emptyUnreadTitle"
                  : "notifications.emptyTitle",
              )}
            </strong>
            <span>
              {t(
                admin
                  ? "notifications.emptyHintAdmin"
                  : "notifications.emptyHintOwner",
              )}
            </span>
          </div>
        ) : (
          groups.map((group) => (
            <section key={group.day} className="notifications-group">
              <h3 className="notifications-day">{group.label}</h3>

              <ul className="notifications-list">
                {group.items.map((notification) => {
                  const { title, body } = describe(notification, t, f);
                  const unread = !notification.readAt;
                  const cat = categoryOf(notification.type);
                  const unbillable = notification.data?.unbillable ?? [];
                  const unbillableCount =
                    notification.data?.unbillableCount ?? 0;
                  const isExpanded = expanded.has(notification.id);
                  const link = linkFor(notification, admin);

                  return (
                    <li
                      key={notification.id}
                      className={`notification-item severity-${notification.severity} ${
                        unread ? "unread" : ""
                      }`}
                    >
                      <div
                        className="notification-icon"
                        aria-label={t(
                          `notifications.severities.${notification.severity}`,
                        )}
                        role="img"
                      >
                        {CATEGORY_ICONS[cat] ?? "♢"}
                      </div>

                      <div className="notification-content">
                        <button
                          type="button"
                          className="notification-main"
                          onClick={() => handleOpen(notification)}
                          disabled={!link && !unread}
                        >
                          <span className="notification-title">
                            {unread && (
                              <span
                                className="notification-dot"
                                aria-label={t("notifications.unread")}
                              />
                            )}
                            {title}
                          </span>

                          {body && (
                            <span className="notification-body">{body}</span>
                          )}
                        </button>

                        {unbillable.length > 0 && (
                          <div className="notification-extra">
                            <button
                              type="button"
                              className="notification-expand"
                              aria-expanded={isExpanded}
                              onClick={() => toggleExpanded(notification.id)}
                            >
                              {isExpanded ? "▾" : "▸"}{" "}
                              {t(
                                isExpanded
                                  ? "notifications.hideSubscribers"
                                  : "notifications.showSubscribers",
                                { count: unbillableCount },
                              )}
                            </button>

                            {isExpanded && (
                              <ul className="notification-sublist">
                                {unbillable.map((s) => (
                                  <li key={s.id}>
                                    <span>{s.fullName}</span>
                                    <small>
                                      {t(`billing.unbillableReason.${s.reason}`)}
                                    </small>
                                  </li>
                                ))}

                                {unbillableCount > unbillable.length && (
                                  <li className="notification-sublist-more">
                                    {t("notifications.andMore", {
                                      count: unbillableCount - unbillable.length,
                                    })}
                                  </li>
                                )}
                              </ul>
                            )}
                          </div>
                        )}

                        <div className="notification-meta">
                          <span className="notification-category">
                            {t(`notifications.categories.${cat}`)}
                          </span>
                          <span aria-hidden="true">·</span>
                          <time
                            dateTime={notification.createdAt}
                            title={new Date(notification.createdAt).toLocaleString(
                              language,
                            )}
                          >
                            {relativeTime(notification.createdAt, language)}
                          </time>
                        </div>
                      </div>

                      <div className="notification-actions">
                        <button
                          type="button"
                          className="notification-action"
                          onClick={() => handleToggleRead(notification)}
                          title={t(
                            unread
                              ? "notifications.markRead"
                              : "notifications.markUnread",
                          )}
                          aria-label={t(
                            unread
                              ? "notifications.markRead"
                              : "notifications.markUnread",
                          )}
                        >
                          {unread ? "✓" : "●"}
                        </button>

                        <button
                          type="button"
                          className="notification-action"
                          onClick={() => handleDismiss(notification)}
                          title={t("notifications.dismiss")}
                          aria-label={t("notifications.dismiss")}
                        >
                          ✕
                        </button>
                      </div>
                    </li>
                  );
                })}
              </ul>
            </section>
          ))
        )}

        {hasMore && !loading && (
          <div className="notifications-more">
            <button
              type="button"
              className="secondary-button"
              onClick={loadMore}
              disabled={loadingMore}
            >
              {loadingMore
                ? t("notifications.loadingMore")
                : t("notifications.loadMore")}
            </button>
          </div>
        )}
      </main>
    </div>
  );
}

export default Notifications;
