import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import Navbar from "../components/Navbar";
import StatCard from "../components/StatCard";
import BarList from "../components/charts/BarList";
import Meter from "../components/charts/Meter";
import PairedColumns from "../components/charts/PairedColumns";
import TrendLine from "../components/charts/TrendLine";
import { useLanguage } from "../context/useLanguage";
import { isAdmin as isAdminRole } from "../services/apiClient";
import { getReport } from "../services/reports/api";
import "../styles/dashboard.css";
import "../styles/charts.css";
import "../styles/users.css";
import "../styles/reports.css";

const PRESETS = [
  { key: "3m", months: 3 },
  { key: "6m", months: 6 },
  { key: "12m", months: 12 },
  { key: "ytd" },
];

function monthInput(date) {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}`;
}

function presetRange(preset) {
  const now = new Date();
  const to = monthInput(now);

  if (preset.key === "ytd") {
    return { from: `${now.getFullYear()}-01`, to };
  }

  const start = new Date(now.getFullYear(), now.getMonth() - (preset.months - 1), 1);
  return { from: monthInput(start), to };
}

function formatMoney(value) {
  return Number(value ?? 0).toLocaleString(undefined, {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}

function formatNumber(value, digits = 1) {
  return Number(value ?? 0).toLocaleString(undefined, {
    maximumFractionDigits: digits,
  });
}

function Reports() {
  const { t, language } = useLanguage();
  const navigate = useNavigate();
  const isAdmin = isAdminRole();

  const [range, setRange] = useState(() => presetRange(PRESETS[1]));
  const [ownerId, setOwnerId] = useState("");
  const [ownerOptions, setOwnerOptions] = useState([]);
  const [report, setReport] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let cancelled = false;

    getReport({ from: range.from, to: range.to, ownerId: ownerId || undefined })
      .then((data) => {
        if (cancelled) return;
        setReport(data);

        // The owner comparison only comes back for the all-owners view; keep its
        // list so the owner picker still works after drilling into one owner.
        if (data.owners) {
          setOwnerOptions(data.owners.map((o) => ({ id: o.ownerId, name: o.ownerName })));
        }
      })
      .catch((err) => {
        console.error("Failed to load report:", err);
        if (!cancelled) setError(err.serverMessage || t("reports.loadError"));
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
    // t changes identity every render; only the filters decide what's fetched.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [range, ownerId]);

  // Every filter change goes through here so the effect only has to fetch.
  const reloadWith = (change) => {
    setLoading(true);
    setError("");
    change();
  };

  const changeRange = (next) => {
    if (next.from && next.to && next.from > next.to) return;
    reloadWith(() => setRange(next));
  };

  const changeOwner = (id) => {
    if (String(id) !== String(ownerId)) reloadWith(() => setOwnerId(String(id)));
  };

  const activePreset = PRESETS.find((p) => {
    const r = presetRange(p);
    return r.from === range.from && r.to === range.to;
  })?.key;

  const spansYears = range.from.slice(0, 4) !== range.to.slice(0, 4);

  const monthLabel = (month) =>
    new Intl.DateTimeFormat(language, {
      month: "short",
      ...(spansYears ? { year: "2-digit" } : {}),
      timeZone: "UTC",
    }).format(new Date(`${month}-01T00:00:00Z`));

  const periodLabel = (month) =>
    new Intl.DateTimeFormat(language, {
      month: "long",
      year: "numeric",
      timeZone: "UTC",
    }).format(new Date(`${month}-01T00:00:00Z`));

  const dayLabel = (value) =>
    value
      ? new Intl.DateTimeFormat(language, { dateStyle: "medium" }).format(new Date(value))
      : "—";

  const compactMoney = (value) =>
    new Intl.NumberFormat(language, {
      notation: "compact",
      maximumFractionDigits: 1,
    }).format(value);

  const amps = (value) => `${formatNumber(value, 2)} A`;

  const showOwner = isAdmin && !ownerId;
  const k = report?.kpis;

  return (
    <div className="dashboard-layout">
      <Navbar />

      <main className="dashboard-content reports-page">
        <div className="reports-header">
          <div className="dashboard-header">
            <h2>{t("reports.title")}</h2>
            <p>
              {isAdmin
                ? ownerId && report?.ownerName
                  ? t("reports.subtitleOwnerDrill", { owner: report.ownerName })
                  : t("reports.subtitleAdmin")
                : t("reports.subtitleOwner")}
            </p>
          </div>

          {isAdmin && ownerId && (
            <button
              type="button"
              className="secondary-button"
              onClick={() => changeOwner("")}
            >
              {t("reports.backToAllOwners")}
            </button>
          )}
        </div>

        <div className="reports-filters">
          <div className="reports-presets" role="group" aria-label={t("reports.range")}>
            {PRESETS.map((preset) => (
              <button
                key={preset.key}
                type="button"
                className={activePreset === preset.key ? "active" : ""}
                aria-pressed={activePreset === preset.key}
                onClick={() => changeRange(presetRange(preset))}
              >
                {t(`reports.presets.${preset.key}`)}
              </button>
            ))}
          </div>

          <label className="reports-field">
            <span>{t("reports.from")}</span>
            <input
              type="month"
              value={range.from}
              max={range.to}
              onChange={(e) => e.target.value && changeRange({ ...range, from: e.target.value })}
            />
          </label>

          <label className="reports-field">
            <span>{t("reports.to")}</span>
            <input
              type="month"
              value={range.to}
              min={range.from}
              onChange={(e) => e.target.value && changeRange({ ...range, to: e.target.value })}
            />
          </label>

          {isAdmin && (
            <label className="reports-field">
              <span>{t("reports.owner")}</span>
              <select value={ownerId} onChange={(e) => changeOwner(e.target.value)}>
                <option value="">{t("reports.allOwners")}</option>
                {ownerOptions.map((o) => (
                  <option key={o.id} value={o.id}>
                    {o.name}
                  </option>
                ))}
              </select>
            </label>
          )}
        </div>

        {error && <div className="dashboard-error">{error}</div>}

        {!report && loading ? (
          <div className="dashboard-empty">{t("reports.loading")}</div>
        ) : !report ? null : (
          <div className={`reports-body ${loading ? "is-refreshing" : ""}`} aria-busy={loading}>
            {/* ------------------------------------------------ 1. overview */}
            <Section title={t("reports.overview")}>
              <div className="stat-grid">
                <StatCard label={t("reports.kpi.billed")} value={formatMoney(k.totalBilled)} />
                <StatCard
                  label={t("reports.kpi.collected")}
                  value={formatMoney(k.totalCollected)}
                  hint={
                    k.totalBilled > 0
                      ? t("reports.kpi.collectedRate", {
                          pct: Math.round((k.totalCollected / k.totalBilled) * 100),
                        })
                      : undefined
                  }
                />
                <StatCard
                  label={t("reports.kpi.outstanding")}
                  value={formatMoney(k.outstanding)}
                  hint={t("reports.kpi.asOfToday")}
                />
                <StatCard
                  label={t("reports.kpi.overdue")}
                  value={k.overdueInvoices}
                  tone={k.overdueInvoices > 0 ? "warning" : undefined}
                  hint={t("reports.kpi.asOfToday")}
                />
                <StatCard
                  label={t("reports.kpi.maintenanceCost")}
                  value={formatMoney(k.maintenanceCost)}
                  hint={t("reports.kpi.jobs", { count: report.maintenanceCost.jobCount })}
                />
                <StatCard
                  label={t("reports.kpi.faultsSchedules")}
                  value={`${k.openFaults} / ${k.overdueSchedules}`}
                  tone={k.openFaults + k.overdueSchedules > 0 ? "critical" : undefined}
                  hint={t("reports.kpi.faultsSchedulesHint", { dueSoon: k.dueSoonSchedules })}
                />
                <StatCard
                  label={t("reports.kpi.activeSubscribers")}
                  value={`${k.activeSubscribers} / ${k.totalSubscribers}`}
                  hint={t("reports.kpi.activeOfTotal")}
                />
                <StatCard
                  label={t("reports.kpi.allocated")}
                  value={`${formatNumber(k.allocatedAmps, 0)} / ${formatNumber(k.capacityAmps, 0)} A`}
                  hint={
                    k.capacityAmps > 0
                      ? t("reports.kpi.allocatedRate", {
                          pct: Math.round((k.allocatedAmps / k.capacityAmps) * 100),
                        })
                      : undefined
                  }
                />
              </div>
            </Section>

            {/* ------------------------------------------------- 2. revenue */}
            <Section title={t("reports.revenue")}>
              <div className="chart-grid">
                <Card wide title={t("reports.revenueTrend")} subtitle={t("reports.revenueTrendHint")}>
                  <PairedColumns
                    data={report.revenueTrend.map((m) => ({ ...m, label: monthLabel(m.month) }))}
                    series={[
                      { key: "billed", label: t("reports.billed") },
                      { key: "collected", label: t("reports.collected") },
                    ]}
                    format={formatMoney}
                    compact={compactMoney}
                    caption={t("reports.revenueTrend")}
                  />
                </Card>

                <Card wide title={t("reports.byGenerator")} subtitle={t("reports.byGeneratorHint")}>
                  <Table
                    empty={t("reports.noData")}
                    rows={report.revenueByGenerator}
                    rowKey={(r) => r.generatorId ?? "manual"}
                    columns={[
                      {
                        label: t("reports.generator"),
                        render: (r) => r.generatorName || t("reports.manualInvoices"),
                      },
                      showOwner && { label: t("reports.owner"), render: (r) => r.ownerName || "—" },
                      { label: t("reports.billed"), numeric: true, render: (r) => formatMoney(r.billed) },
                      { label: t("reports.collected"), numeric: true, render: (r) => formatMoney(r.collected) },
                      { label: t("reports.outstandingNow"), numeric: true, render: (r) => formatMoney(r.outstanding) },
                    ]}
                  />
                </Card>

                <Card
                  wide
                  title={t("reports.overdueList")}
                  subtitle={
                    report.overdueTotalCount > report.overdue.length
                      ? t("reports.overdueCapped", {
                          shown: report.overdue.length,
                          total: report.overdueTotalCount,
                        })
                      : t("reports.overdueListHint")
                  }
                >
                  <Table
                    empty={t("reports.noOverdue")}
                    rows={report.overdue}
                    rowKey={(r) => r.invoiceId}
                    onRowClick={isAdmin ? undefined : () => navigate("/billing")}
                    columns={[
                      { label: t("reports.subscriber"), render: (r) => r.subscriberName },
                      showOwner && { label: t("reports.owner"), render: (r) => r.ownerName || "—" },
                      { label: t("reports.period"), render: (r) => periodLabel(r.period) },
                      { label: t("reports.dueDate"), render: (r) => dayLabel(r.dueDate) },
                      {
                        label: t("reports.daysOverdue"),
                        numeric: true,
                        render: (r) => <span className="reports-overdue">{r.daysOverdue}</span>,
                      },
                      { label: t("reports.remaining"), numeric: true, render: (r) => formatMoney(r.remaining) },
                    ]}
                  />
                </Card>
              </div>
            </Section>

            {/* --------------------------------------------- 3. maintenance */}
            <Section title={t("reports.maintenance")}>
              <div className="chart-grid">
                <Card title={t("reports.costByType")} subtitle={t("reports.costBreakdownHint")}>
                  {report.maintenanceCost.byType.length === 0 ? (
                    <Empty text={t("reports.noCompletedJobs")} />
                  ) : (
                    <BarList
                      className="money-values"
                      data={report.maintenanceCost.byType.map((c) => ({
                        label: t(`maintenance.types.${c.type}`),
                        value: c.totalCost,
                      }))}
                      format={formatMoney}
                      valueLabel={t("reports.cost")}
                    />
                  )}
                </Card>

                <Card title={t("reports.costByPart")} subtitle={t("reports.costBreakdownHint")}>
                  {report.maintenanceCost.byPartCategory.length === 0 ? (
                    <Empty text={t("reports.noParts")} />
                  ) : (
                    <BarList
                      className="money-values"
                      data={report.maintenanceCost.byPartCategory.map((c) => ({
                        label: t(`maintenance.partCategories.${c.category}`),
                        value: c.totalCost,
                      }))}
                      format={formatMoney}
                      valueLabel={t("reports.cost")}
                    />
                  )}
                </Card>

                <Card wide title={t("reports.jobsByGenerator")} subtitle={t("reports.jobsByGeneratorHint")}>
                  <Table
                    empty={t("reports.noGenerators")}
                    rows={report.jobsByGenerator}
                    rowKey={(r) => r.generatorId}
                    columns={[
                      { label: t("reports.generator"), render: (r) => r.generatorName },
                      showOwner && { label: t("reports.owner"), render: (r) => r.ownerName || "—" },
                      { label: t("reports.completed"), numeric: true, render: (r) => r.completed },
                      { label: t("reports.scheduled"), numeric: true, render: (r) => r.scheduled },
                      {
                        label: t("reports.overdue"),
                        numeric: true,
                        render: (r) => (
                          <span className={r.overdue > 0 ? "reports-overdue" : ""}>{r.overdue}</span>
                        ),
                      },
                    ]}
                  />
                </Card>

                {report.technicians && (
                  <Card wide title={t("reports.technicians")} subtitle={t("reports.techniciansHint")}>
                    <Table
                      empty={t("reports.noTechnicians")}
                      rows={report.technicians}
                      rowKey={(r) => r.technicianUserId}
                      columns={[
                        {
                          label: t("common.name"),
                          render: (r) => (
                            <>
                              {r.fullName}
                              {!r.isActive && (
                                <span className="status-badge status-inactive reports-inline-badge">
                                  {t("common.inactive")}
                                </span>
                              )}
                            </>
                          ),
                        },
                        { label: t("reports.currentJobs"), numeric: true, render: (r) => r.currentAssignments },
                        {
                          label: t("reports.overdue"),
                          numeric: true,
                          render: (r) => (
                            <span className={r.overdueAssignments > 0 ? "reports-overdue" : ""}>
                              {r.overdueAssignments}
                            </span>
                          ),
                        },
                        { label: t("reports.completedThisMonth"), numeric: true, render: (r) => r.completedThisMonth },
                        { label: t("reports.completedTotal"), numeric: true, render: (r) => r.completedJobs },
                        { label: t("reports.lastCompleted"), render: (r) => dayLabel(r.lastCompletedDate) },
                      ]}
                    />
                  </Card>
                )}
              </div>
            </Section>

            {/* ------------------------------------------ 4. fuel & health */}
            <Section title={t("reports.fuelHealth")}>
              <div className="chart-grid">
                <Card wide title={t("reports.fuel")} subtitle={t("reports.fuelHint")}>
                  <Table
                    empty={t("reports.noGenerators")}
                    rows={report.fuel}
                    rowKey={(r) => r.generatorId}
                    columns={[
                      { label: t("reports.generator"), render: (r) => r.generatorName },
                      showOwner && { label: t("reports.owner"), render: (r) => r.ownerName || "—" },
                      { label: t("reports.litersAdded"), numeric: true, render: (r) => formatNumber(r.litersAdded) },
                      { label: t("reports.fuelCost"), numeric: true, render: (r) => formatMoney(r.fuelCost) },
                      {
                        label: t("reports.runHours"),
                        numeric: true,
                        render: (r) => (r.runHours == null ? "—" : formatNumber(r.runHours)),
                      },
                      {
                        label: t("reports.costPerHour"),
                        numeric: true,
                        render: (r) => (r.costPerRunHour == null ? "—" : formatMoney(r.costPerRunHour)),
                      },
                    ]}
                  />
                </Card>

                <Card wide title={t("reports.health")} subtitle={t("reports.healthHint")}>
                  <Table
                    empty={t("reports.noGenerators")}
                    rows={report.health}
                    rowKey={(r) => r.generatorId}
                    onRowClick={isAdmin ? undefined : () => navigate("/generators")}
                    columns={[
                      { label: t("reports.generator"), render: (r) => r.generatorName },
                      showOwner && { label: t("reports.owner"), render: (r) => r.ownerName || "—" },
                      { label: t("common.status"), render: (r) => t(`generators.statuses.${r.status}`) },
                      { label: t("reports.lastReading"), render: (r) => dayLabel(r.lastReadingDate) },
                      {
                        label: t("reports.runHoursTotal"),
                        numeric: true,
                        render: (r) => (r.runHours == null ? "—" : formatNumber(r.runHours)),
                      },
                      {
                        label: t("reports.oil"),
                        render: (r) => (r.oilStatus ? t(`generators.oil.${r.oilStatus}`) : "—"),
                      },
                      {
                        label: t("reports.temp"),
                        numeric: true,
                        render: (r) => (r.tempC == null ? "—" : `${formatNumber(r.tempC)} °C`),
                      },
                      {
                        label: t("reports.flags"),
                        render: (r) =>
                          r.flags.length === 0 ? (
                            <span className="reports-flag reports-flag-ok">✓ {t("reports.flag.ok")}</span>
                          ) : (
                            <span className="reports-flags">
                              {r.flags.map((flag) => (
                                <span key={flag} className={`reports-flag reports-flag-${flag}`}>
                                  ⚠ {t(`reports.flag.${flag}`, { count: r.openFaults })}
                                </span>
                              ))}
                            </span>
                          ),
                      },
                    ]}
                  />
                </Card>
              </div>
            </Section>

            {/* -------------------------------------- 5. capacity & subscribers */}
            <Section title={t("reports.capacitySubscribers")}>
              <div className="chart-grid">
                <Card title={t("reports.capacity")} subtitle={t("reports.capacityHint")}>
                  {report.capacity.length === 0 ? (
                    <Empty text={t("reports.noGenerators")} />
                  ) : (
                    <div className="reports-meters">
                      {report.capacity.map((c) => (
                        <div
                          key={c.generatorId}
                          className={`reports-meter ${c.isActive ? "" : "is-inactive"}`}
                        >
                          <Meter
                            label={
                              showOwner && c.ownerName
                                ? `${c.generatorName} · ${c.ownerName}`
                                : c.generatorName
                            }
                            value={c.allocatedAmps}
                            total={c.totalAmps}
                            format={amps}
                          />
                          <small>
                            {c.isActive
                              ? t("reports.capacitySubscribersCount", { count: c.activeSubscribers })
                              : t("common.inactive")}
                          </small>
                        </div>
                      ))}
                    </div>
                  )}
                </Card>

                <Card title={t("reports.growth")} subtitle={t("reports.growthHint")}>
                  <TrendLine
                    data={report.subscriberGrowth.map((m) => ({
                      label: monthLabel(m.month),
                      value: m.newSubscribers,
                    }))}
                    seriesLabel={t("reports.newSubscribers")}
                    tableCaption={t("reports.growth")}
                  />
                </Card>

                <Card wide title={t("reports.byBuilding")} subtitle={t("reports.byBuildingHint")}>
                  <Table
                    empty={t("reports.noSubscribers")}
                    rows={report.buildings}
                    rowKey={(r) => r.buildingId ?? "none"}
                    columns={[
                      { label: t("reports.building"), render: (r) => r.buildingName || t("reports.noBuilding") },
                      { label: t("common.active"), numeric: true, render: (r) => r.active },
                      { label: t("common.inactive"), numeric: true, render: (r) => r.inactive },
                      { label: t("reports.total"), numeric: true, render: (r) => r.active + r.inactive },
                    ]}
                  />
                </Card>
              </div>
            </Section>

            {/* ---------------------------------------- 6. owner comparison */}
            {report.owners && (
              <Section title={t("reports.ownerComparison")}>
                <Card wide title={t("reports.ownerComparison")} subtitle={t("reports.ownerComparisonHint")}>
                  <Table
                    empty={t("reports.noOwners")}
                    rows={report.owners}
                    rowKey={(r) => r.ownerId}
                    onRowClick={(r) => changeOwner(r.ownerId)}
                    rowLabel={(r) => t("reports.openOwnerReport", { owner: r.ownerName })}
                    columns={[
                      {
                        label: t("reports.owner"),
                        render: (r) => (
                          <>
                            {r.ownerName}
                            {!r.isActive && (
                              <span className="status-badge status-inactive reports-inline-badge">
                                {t("common.inactive")}
                              </span>
                            )}
                          </>
                        ),
                      },
                      { label: t("reports.collected"), numeric: true, render: (r) => formatMoney(r.collected) },
                      { label: t("reports.outstandingNow"), numeric: true, render: (r) => formatMoney(r.outstanding) },
                      { label: t("reports.kpi.maintenanceCost"), numeric: true, render: (r) => formatMoney(r.maintenanceCost) },
                      { label: t("reports.kpi.activeSubscribers"), numeric: true, render: (r) => r.activeSubscribers },
                      { label: t("reports.activeGenerators"), numeric: true, render: (r) => r.activeGenerators },
                      {
                        label: t("common.actions"),
                        render: (r) => (
                          <button
                            type="button"
                            className="secondary-button small"
                            onClick={(e) => {
                              e.stopPropagation();
                              navigate("/subscribers", { state: { ownerId: r.ownerId } });
                            }}
                          >
                            {t("subscribers.viewSubscribers")}
                          </button>
                        ),
                      },
                    ]}
                  />
                </Card>
              </Section>
            )}
          </div>
        )}
      </main>
    </div>
  );
}

function Section({ title, children }) {
  return (
    <section className="reports-section">
      <h3 className="reports-section-title">{title}</h3>
      {children}
    </section>
  );
}

function Card({ title, subtitle, wide, children }) {
  return (
    <div className={`chart-card ${wide ? "chart-card-wide" : ""}`}>
      <div className="chart-card-header">
        <h3>{title}</h3>
        {subtitle && <p>{subtitle}</p>}
      </div>
      {children}
    </div>
  );
}

function Empty({ text }) {
  return <div className="reports-empty">{text}</div>;
}

// `columns` may contain `false` entries (role-dependent columns), which are skipped.
function Table({ rows, columns, rowKey, empty, onRowClick, rowLabel }) {
  const visible = columns.filter(Boolean);

  if (rows.length === 0) {
    return <Empty text={empty} />;
  }

  return (
    <div className="reports-table-wrap">
      <table className="users-table reports-table">
        <thead>
          <tr>
            {visible.map((c) => (
              <th key={c.label} className={c.numeric ? "numeric" : ""}>
                {c.label}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr
              key={rowKey(row)}
              className={onRowClick ? "is-clickable" : ""}
              onClick={onRowClick ? () => onRowClick(row) : undefined}
              onKeyDown={
                onRowClick
                  ? (e) => {
                      if (e.target !== e.currentTarget) return;
                      if (e.key === "Enter" || e.key === " ") {
                        e.preventDefault();
                        onRowClick(row);
                      }
                    }
                  : undefined
              }
              tabIndex={onRowClick ? 0 : undefined}
              title={onRowClick && rowLabel ? rowLabel(row) : undefined}
            >
              {visible.map((c) => (
                <td key={c.label} className={c.numeric ? "numeric" : ""}>
                  {c.render(row)}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export default Reports;
