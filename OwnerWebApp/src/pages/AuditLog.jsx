import { useEffect, useState } from "react";
import Navbar from "../components/Navbar";
import { useLanguage } from "../context/useLanguage";
import { getAuditLogs } from "../services/auditLogs/api";
import "../styles/users.css";

const PAGE_SIZE = 100;

function AuditLog() {
  const { t, language } = useLanguage();
  const [entries, setEntries] = useState([]);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [hasMore, setHasMore] = useState(false);
  const [failed, setFailed] = useState(false);
  const [search, setSearch] = useState("");

  useEffect(() => {
    let cancelled = false;

    getAuditLogs({ limit: PAGE_SIZE })
      .then((data) => {
        if (cancelled) return;
        setEntries(data);
        setHasMore(data.length === PAGE_SIZE);
      })
      .catch((err) => {
        console.error("Failed to load audit log:", err);
        if (!cancelled) setFailed(true);
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, []);

  const loadMore = async () => {
    setLoadingMore(true);

    try {
      const data = await getAuditLogs({
        before: entries[entries.length - 1].id,
        limit: PAGE_SIZE,
      });

      setEntries((prev) => [...prev, ...data]);
      setHasMore(data.length === PAGE_SIZE);
    } catch (err) {
      console.error("Failed to load older audit entries:", err);
      setFailed(true);
    } finally {
      setLoadingMore(false);
    }
  };

  const formatTime = (value) =>
    new Intl.DateTimeFormat(language, {
      dateStyle: "medium",
      timeStyle: "medium",
    }).format(new Date(value));

  const q = search.trim().toLowerCase();

  const visibleEntries = q
    ? entries.filter((entry) =>
        [entry.action, entry.actorName, entry.details, entry.clientIp, entry.targetType]
          .some((value) => value?.toLowerCase().includes(q)),
      )
    : entries;

  return (
    <div className="users-layout">
      <Navbar />

      <main className="users-page">
        <div className="users-header">
          <div>
            <h2>{t("auditLog.title")}</h2>
            <p>{t("auditLog.subtitle")}</p>
          </div>
        </div>

        <div className="users-toolbar">
          <input
            type="text"
            className="users-search"
            placeholder={t("auditLog.searchPlaceholder")}
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
        </div>

        {failed && <div className="users-error">{t("auditLog.loadError")}</div>}

        <div className="users-table-wrap">
          {loading ? (
            <div className="users-empty">{t("auditLog.loading")}</div>
          ) : visibleEntries.length === 0 ? (
            <div className="users-empty">{t("auditLog.empty")}</div>
          ) : (
            <table className="users-table">
              <thead>
                <tr>
                  <th>{t("auditLog.time")}</th>
                  <th>{t("auditLog.action")}</th>
                  <th>{t("auditLog.user")}</th>
                  <th>{t("auditLog.target")}</th>
                  <th>{t("auditLog.details")}</th>
                  <th>{t("auditLog.ip")}</th>
                  <th>{t("common.status")}</th>
                </tr>
              </thead>

              <tbody>
                {visibleEntries.map((entry) => (
                  <tr key={entry.id}>
                    <td>{formatTime(entry.occurredAt)}</td>
                    <td>{entry.action}</td>
                    <td>
                      {entry.actorName ||
                        (entry.actorId ? `#${entry.actorId}` : "—")}
                      <br />
                      <small>{entry.actorType}</small>
                    </td>
                    <td>
                      {entry.targetType
                        ? `${entry.targetType} #${entry.targetId}`
                        : "—"}
                    </td>
                    <td>{entry.details || "—"}</td>
                    <td>{entry.clientIp || "—"}</td>
                    <td>
                      <span
                        className={`status-badge ${
                          entry.succeeded ? "status-active" : "status-inactive"
                        }`}
                      >
                        {entry.succeeded
                          ? t("auditLog.success")
                          : t("auditLog.failed")}
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>

        {hasMore && !loading && (
          <div className="users-toolbar">
            <button
              type="button"
              className="secondary-button"
              onClick={loadMore}
              disabled={loadingMore}
            >
              {loadingMore ? t("auditLog.loadingMore") : t("auditLog.loadMore")}
            </button>
          </div>
        )}
      </main>
    </div>
  );
}

export default AuditLog;
