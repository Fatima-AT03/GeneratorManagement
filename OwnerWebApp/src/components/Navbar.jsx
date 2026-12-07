import { useEffect, useState } from "react";
import { NavLink, useNavigate } from "react-router-dom";
import { useLanguage } from "../context/useLanguage";
import { avatarSrc, clearSession, isAdmin } from "../services/apiClient";
import { logout } from "../services/login/api";
import {
  getUnreadCount,
  UNREAD_CHANGED_EVENT,
} from "../services/notifications/api";
import "../styles/navbar.css";

const UNREAD_POLL_MS = 60_000;

function useUnreadCount() {
  const [count, setCount] = useState(0);

  useEffect(() => {
    // The notifications API refuses sessions that still owe a password change.
    if (localStorage.getItem("mustChangePassword") === "true") return;

    let cancelled = false;

    const refresh = () => {
      if (document.visibilityState === "hidden") return;

      getUnreadCount()
        .then((data) => {
          if (!cancelled) setCount(data.total ?? 0);
        })
        .catch(() => {});
    };

    refresh();

    const timer = setInterval(refresh, UNREAD_POLL_MS);
    window.addEventListener(UNREAD_CHANGED_EVENT, refresh);
    document.addEventListener("visibilitychange", refresh);

    return () => {
      cancelled = true;
      clearInterval(timer);
      window.removeEventListener(UNREAD_CHANGED_EVENT, refresh);
      document.removeEventListener("visibilitychange", refresh);
    };
  }, []);

  return count;
}

function Navbar() {
  const { t } = useLanguage();
  const navigate = useNavigate();
  const admin = isAdmin();
  const fullName = localStorage.getItem("fullName") || "";
  const role = localStorage.getItem("role") || "";
  const avatar = avatarSrc(localStorage.getItem("avatarUrl"));
  const unreadCount = useUnreadCount();

  const handleLogout = async () => {
    await logout();
    clearSession();

    window.location.href = "/login";
  };

  return (
    <aside className="navbar">
      <div className="navbar-logo">
        <div className="navbar-logo-icon">⚡</div>

        <span>
          Gen<span>Pro</span>
        </span>
      </div>

      <div className="navbar-section">
        <span className="navbar-section-title">{t("nav.main")}</span>

        <NavLink
          to="/dashboard"
          className={({ isActive }) =>
            `navbar-link ${isActive ? "active" : ""}`
          }
        >
          <span className="navbar-icon">▣</span>
          <span>{t("nav.dashboard")}</span>
        </NavLink>

        <NavLink
          to="/users"
          className={({ isActive }) =>
            `navbar-link ${isActive ? "active" : ""}`
          }
        >
          <span className="navbar-icon">☺</span>
          <span>{t("nav.users")}</span>
        </NavLink>

        <NavLink
          to="/subscribers"
          className={({ isActive }) =>
            `navbar-link ${isActive ? "active" : ""}`
          }
        >
          <span className="navbar-icon">♙</span>
          <span>{t("nav.subscribers")}</span>
        </NavLink>

        {!admin && (
          <>
            <NavLink
              to="/generators"
              className={({ isActive }) =>
                `navbar-link ${isActive ? "active" : ""}`
              }
            >
              <span className="navbar-icon">⚡</span>
              <span>{t("nav.generators")}</span>
            </NavLink>

            <NavLink
              to="/billing"
              className={({ isActive }) =>
                `navbar-link ${isActive ? "active" : ""}`
              }
            >
              <span className="navbar-icon">▤</span>
              <span>{t("nav.billing")}</span>
            </NavLink>
          </>
        )}
      </div>

      <div className="navbar-section">
        <span className="navbar-section-title">{t("nav.management")}</span>

        {!admin && (
          <NavLink
            to="/maintenance"
            className={({ isActive }) =>
              `navbar-link ${isActive ? "active" : ""}`
            }
          >
            <span className="navbar-icon">⚙</span>
            <span>{t("nav.maintenance")}</span>
          </NavLink>
        )}

        <NavLink
          to="/reports"
          className={({ isActive }) =>
            `navbar-link ${isActive ? "active" : ""}`
          }
        >
          <span className="navbar-icon">▥</span>
          <span>{t("nav.reports")}</span>
        </NavLink>

        <NavLink
          to="/notifications"
          className={({ isActive }) =>
            `navbar-link ${isActive ? "active" : ""}`
          }
        >
          <span className="navbar-icon">♢</span>
          <span>{t("nav.notifications")}</span>

          {unreadCount > 0 && (
            <span
              className="navbar-badge"
              aria-label={t("notifications.unreadCount", {
                count: unreadCount,
              })}
            >
              {unreadCount > 99 ? "99+" : unreadCount}
            </span>
          )}
        </NavLink>

        {admin && (
          <NavLink
            to="/audit-log"
            className={({ isActive }) =>
              `navbar-link ${isActive ? "active" : ""}`
            }
          >
            <span className="navbar-icon">☰</span>
            <span>{t("nav.auditLog")}</span>
          </NavLink>
        )}
      </div>

      <div className="navbar-bottom">
        <NavLink
          to="/settings"
          className={({ isActive }) =>
            `navbar-link ${isActive ? "active" : ""}`
          }
        >
          <span className="navbar-icon">⚙</span>
          <span>{t("nav.settings")}</span>
        </NavLink>

        <div className="navbar-divider"></div>

        <button
          type="button"
          className="navbar-profile"
          onClick={() => navigate("/settings")}
        >
          <div className="profile-avatar">
            {avatar ? (
              <img
                src={avatar}
                alt=""
                style={{
                  width: "100%",
                  height: "100%",
                  objectFit: "cover",
                  borderRadius: "inherit",
                }}
              />
            ) : (
              fullName?.charAt(0)?.toUpperCase() || "?"
            )}
          </div>

          <div className="profile-info">
            <strong>{fullName}</strong>
            <span>{role}</span>
          </div>
        </button>

        <button className="logout-button" onClick={handleLogout}>
          <span className="navbar-icon">↪</span>
          <span>{t("nav.logout")}</span>
        </button>
      </div>
    </aside>
  );
}

export default Navbar;
