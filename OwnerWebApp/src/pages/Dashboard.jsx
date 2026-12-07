import { useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import Navbar from "../components/Navbar";
import { useLanguage } from "../context/useLanguage";
import { isAdmin as isAdminRole } from "../services/apiClient";
import { getSubscribers, getBuildings } from "../services/subscribers/api";
import { getUsers } from "../services/users/api";
import Meter from "../components/charts/Meter";
import BarList from "../components/charts/BarList";
import TrendLine from "../components/charts/TrendLine";
import StatCard from "../components/StatCard";
import "../styles/dashboard.css";
import "../styles/charts.css";

function monthlyGrowth(subscribers, language) {
  const now = new Date();
  const formatter = new Intl.DateTimeFormat(language, { month: "short" });

  const months = Array.from({ length: 6 }, (_, i) => {
    const d = new Date(now.getFullYear(), now.getMonth() - (5 - i), 1);
    return {
      key: `${d.getFullYear()}-${d.getMonth()}`,
      label: formatter.format(d),
      value: 0,
    };
  });

  subscribers.forEach((s) => {
    if (!s.createdAt) return;
    const d = new Date(s.createdAt);
    const key = `${d.getFullYear()}-${d.getMonth()}`;
    const bucket = months.find((m) => m.key === key);
    if (bucket) bucket.value += 1;
  });

  return months;
}

function Dashboard() {
  const { t, language } = useLanguage();
  const navigate = useNavigate();

  const isAdmin = isAdminRole();
  const fullName = localStorage.getItem("fullName") || "";

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const [stats, setStats] = useState(null);
  const [owners, setOwners] = useState([]);
  const [growth, setGrowth] = useState([]);

  useEffect(() => {
    let cancelled = false;

    const loadData = async () => {
      try {
        if (isAdmin) {
          const [subscribers, buildings, users] = await Promise.all([
            getSubscribers(),
            getBuildings(),
            getUsers(),
          ]);

          if (cancelled) return;

          const ownerUsers = users.filter((u) => u.roleName === "GeneratorOwner");

          setStats({
            owners: ownerUsers.length,
            subscribers: subscribers.length,
            activeSubscribers: subscribers.filter((s) => s.isActive).length,
            buildings: buildings.length,
            users: users.length,
          });

          setOwners(
            ownerUsers
              .map((owner) => {
                const ownerSubscribers = subscribers.filter(
                  (s) => s.ownerId === owner.id,
                );

                return {
                  id: owner.id,
                  fullName: owner.fullName,
                  isActive: owner.isActive,
                  subscriberCount: ownerSubscribers.length,
                  activeSubscriberCount: ownerSubscribers.filter(
                    (s) => s.isActive,
                  ).length,
                };
              })
              .sort((a, b) => b.subscriberCount - a.subscriberCount),
          );

          setGrowth(monthlyGrowth(subscribers, language));
        } else {
          const [subscribers, buildings] = await Promise.all([
            getSubscribers(),
            getBuildings(),
          ]);

          if (cancelled) return;

          setStats({
            subscribers: subscribers.length,
            activeSubscribers: subscribers.filter((s) => s.isActive).length,
            buildings: buildings.filter((b) => b.subscriberCount > 0).length,
          });

          setGrowth(monthlyGrowth(subscribers, language));
        }
      } catch (err) {
        console.error("Failed to load dashboard data:", err);
        if (!cancelled) setError(t("dashboard.loadError"));
      } finally {
        if (!cancelled) setLoading(false);
      }
    };

    loadData();

    return () => {
      cancelled = true;
    };
  }, [isAdmin, language, t]);

  const ownerBars = useMemo(
    () =>
      owners
        .filter((o) => o.subscriberCount > 0)
        .slice(0, 8)
        .map((o) => ({ label: o.fullName, value: o.subscriberCount })),
    [owners],
  );

  const goToOwnerSubscribers = (ownerId) => {
    navigate("/subscribers", { state: { ownerId } });
  };

  return (
    <div className="dashboard-layout">
      <Navbar />

      <main className="dashboard-content">
        <div className="dashboard-header">
          <h2>{t("dashboard.welcomeBack", { name: fullName })}</h2>
          <p>
            {isAdmin
              ? t("dashboard.subtitleAdmin")
              : t("dashboard.subtitleOwner")}
          </p>
        </div>

        {loading ? (
          <div className="dashboard-empty">{t("dashboard.loading")}</div>
        ) : error ? (
          <div className="dashboard-error">{error}</div>
        ) : (
          <>
            <div className="stat-grid">
              {isAdmin ? (
                <>
                  <StatCard label={t("dashboard.statOwners")} value={stats.owners} />
                  <StatCard
                    label={t("dashboard.statSubscribers")}
                    value={stats.subscribers}
                  />
                  <StatCard
                    label={t("dashboard.statBuildings")}
                    value={stats.buildings}
                  />
                  <StatCard label={t("dashboard.statUsers")} value={stats.users} />
                </>
              ) : (
                <>
                  <StatCard
                    label={t("dashboard.statSubscribers")}
                    value={stats.subscribers}
                  />
                  <StatCard
                    label={t("dashboard.statActiveSubscribers")}
                    value={stats.activeSubscribers}
                  />
                  <StatCard
                    label={t("dashboard.statBuildings")}
                    value={stats.buildings}
                  />
                </>
              )}
            </div>

            <div className="chart-grid">
              <div className="chart-card chart-card-wide">
                <div className="chart-card-header">
                  <h3>{t("dashboard.growthTitle")}</h3>
                  <p>{t("dashboard.growthSubtitle")}</p>
                </div>

                <TrendLine
                  data={growth}
                  seriesLabel={t("dashboard.statSubscribers")}
                  tableCaption={t("dashboard.growthTitle")}
                />
              </div>

              <div className="chart-card">
                <div className="chart-card-header">
                  <h3>{t("dashboard.statActiveSubscribers")}</h3>
                </div>

                <Meter
                  label={t("dashboard.statActiveSubscribers")}
                  value={stats.activeSubscribers}
                  total={stats.subscribers}
                />
              </div>

              {isAdmin && ownerBars.length > 0 && (
                <div className="chart-card chart-card-wide">
                  <div className="chart-card-header">
                    <h3>{t("dashboard.subscribersByOwner")}</h3>
                    <p>{t("dashboard.subscribersByOwnerSubtitle")}</p>
                  </div>

                  <BarList
                    data={ownerBars}
                    valueLabel={t("dashboard.statSubscribers")}
                  />
                </div>
              )}
            </div>

            {isAdmin && (
              <div className="owners-overview">
                <div className="owners-overview-header">
                  <h3>{t("dashboard.ownersOverview")}</h3>
                  <p>{t("dashboard.ownersOverviewSubtitle")}</p>
                </div>

                {owners.length === 0 ? (
                  <div className="dashboard-empty">
                    {t("dashboard.noOwnersYet")}
                  </div>
                ) : (
                  <table className="owners-table">
                    <thead>
                      <tr>
                        <th>{t("common.name")}</th>
                        <th>{t("common.status")}</th>
                        <th>{t("dashboard.statSubscribers")}</th>
                        <th>{t("common.active")}</th>
                        <th className="actions-col">{t("common.actions")}</th>
                      </tr>
                    </thead>

                    <tbody>
                      {owners.map((owner) => (
                        <tr key={owner.id}>
                          <td>{owner.fullName}</td>

                          <td>
                            <span
                              className={`status-badge ${
                                owner.isActive
                                  ? "status-active"
                                  : "status-inactive"
                              }`}
                            >
                              {owner.isActive
                                ? t("common.active")
                                : t("common.inactive")}
                            </span>
                          </td>

                          <td>{owner.subscriberCount}</td>
                          <td>{owner.activeSubscriberCount}</td>

                          <td className="actions-col">
                            <button
                              className="secondary-button small"
                              onClick={() => goToOwnerSubscribers(owner.id)}
                            >
                              {t("subscribers.viewSubscribers")}
                            </button>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                )}
              </div>
            )}
          </>
        )}
      </main>
    </div>
  );
}

export default Dashboard;
