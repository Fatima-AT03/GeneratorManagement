import { useEffect, useMemo, useState } from "react";
import {
  getOverview,
  getSchedules,
  createSchedule,
  updateSchedule,
  deleteSchedule,
  getRecords,
  createRecord,
  updateRecord,
  completeRecord,
  deleteRecord,
  uploadDocument,
  deleteDocument,
  getFaults,
  createFault,
  updateFaultStatus,
  deleteFault,
  getTechnicians,
} from "../services/maintenance/api";
import { getGeneratorOptions } from "../services/generators/api";
import { ASSET_BASE_URL } from "../services/apiClient";

import Navbar from "../components/Navbar";
import ConfirmDialog from "../components/ConfirmDialog";
import { useLanguage } from "../context/useLanguage";
import "../styles/subscribers.css";
import "../styles/generators.css";
import "../styles/maintenance.css";

const TABS = ["overview", "jobs", "schedules", "faults", "technicians"];

const TYPES = [
  "OilChange",
  "FilterChange",
  "CoolantChange",
  "GeneralService",
  "Inspection",
  "Repair",
  "Other",
];

const JOB_STATUSES = ["Scheduled", "InProgress", "Completed", "Cancelled"];
const PART_CATEGORIES = ["Oil", "Filter", "Coolant", "Other"];
const SEVERITIES = ["Warning", "Alarm", "Shutdown"];
const DOCUMENT_TYPES = ["Invoice", "ServiceReport", "Photo"];

function parseApiDate(value) {
  return new Date(/Z|[+-]\d\d:\d\d$/i.test(value) ? value : `${value}Z`);
}

function formatDate(value) {
  return value ? parseApiDate(value).toLocaleDateString() : "—";
}

function formatNumber(value, maximumFractionDigits = 2) {
  return value == null
    ? "—"
    : Number(value).toLocaleString(undefined, { maximumFractionDigits });
}

function formatHours(value) {
  return value == null ? "—" : `${formatNumber(value, 1)} h`;
}

function todayInput() {
  const now = new Date();

  return new Date(now.getTime() - now.getTimezoneOffset() * 60000)
    .toISOString()
    .slice(0, 10);
}

function dateInputToApi(dateInput) {
  return dateInput === todayInput()
    ? new Date().toISOString()
    : `${dateInput}T12:00:00Z`;
}

function apiDateToInput(value) {
  return value ? parseApiDate(value).toISOString().slice(0, 10) : "";
}

function formatFileSize(bytes) {
  return bytes >= 1024 * 1024
    ? `${(bytes / (1024 * 1024)).toFixed(1)} MB`
    : `${Math.max(1, Math.round(bytes / 1024))} KB`;
}

/// Describes a schedule's interval as "250 h · 180 d", skipping whatever isn't set.
function describeInterval(schedule, t) {
  return (
    [
      schedule.intervalHours == null
        ? null
        : t("maintenance.everyHours", {
            hours: formatNumber(schedule.intervalHours, 1),
          }),
      schedule.intervalDays == null
        ? null
        : t("maintenance.everyDays", { days: schedule.intervalDays }),
    ]
      .filter(Boolean)
      .join(" · ") || "—"
  );
}

function fetchAll() {
  return Promise.all([
    getOverview(),
    getRecords(),
    getSchedules(),
    getFaults(),
    getTechnicians(),
    getGeneratorOptions(),
  ]);
}

function Maintenance() {
  const { t } = useLanguage();

  const [tab, setTab] = useState("overview");

  const [overview, setOverview] = useState(null);
  const [jobs, setJobs] = useState([]);
  const [schedules, setSchedules] = useState([]);
  const [faults, setFaults] = useState([]);
  const [technicians, setTechnicians] = useState([]);
  const [generators, setGenerators] = useState([]);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const [generatorFilter, setGeneratorFilter] = useState("");
  const [statusFilter, setStatusFilter] = useState("");

  const [jobModal, setJobModal] = useState(null);
  const [completeTarget, setCompleteTarget] = useState(null);
  const [documentsTarget, setDocumentsTarget] = useState(null);
  const [scheduleModal, setScheduleModal] = useState(null);
  const [faultModal, setFaultModal] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState(null);

  const applyAll = ([
    overviewData,
    jobData,
    scheduleData,
    faultData,
    technicianData,
    generatorData,
  ]) => {
    setOverview(overviewData);
    setJobs(jobData);
    setSchedules(scheduleData);
    setFaults(faultData);
    setTechnicians(technicianData);
    setGenerators(generatorData);
  };

  useEffect(() => {
    let cancelled = false;

    const load = async () => {
      try {
        const data = await fetchAll();

        if (!cancelled) applyAll(data);
      } catch (err) {
        console.error("Failed to load maintenance:", err);
        if (!cancelled) setError(t("maintenance.loadError"));
      } finally {
        if (!cancelled) setLoading(false);
      }
    };

    load();

    return () => {
      cancelled = true;
    };
  }, [t]);

  const refresh = async () => {
    try {
      applyAll(await fetchAll());
    } catch (err) {
      console.error("Failed to refresh maintenance:", err);
      setError(t("maintenance.loadError"));
    }
  };

  const generatorId = generatorFilter === "" ? null : Number(generatorFilter);

  const visibleJobs = useMemo(
    () =>
      jobs.filter(
        (job) =>
          (generatorId === null || job.generatorId === generatorId) &&
          (statusFilter === "" || job.status === statusFilter),
      ),
    [jobs, generatorId, statusFilter],
  );

  const visibleSchedules = useMemo(
    () =>
      schedules.filter(
        (schedule) =>
          generatorId === null || schedule.generatorId === generatorId,
      ),
    [schedules, generatorId],
  );

  const visibleFaults = useMemo(
    () =>
      faults.filter(
        (fault) => generatorId === null || fault.generatorId === generatorId,
      ),
    [faults, generatorId],
  );

  const handleSaveJob = async (data) => {
    if (jobModal?.job) {
      await updateRecord(jobModal.job.id, data);
    } else {
      await createRecord(data);
    }

    setJobModal(null);
    await refresh();
  };

  const handleCompleteJob = async (data) => {
    await completeRecord(completeTarget.id, data);

    setCompleteTarget(null);
    await refresh();
  };

  const handleSaveSchedule = async (data) => {
    if (scheduleModal?.schedule) {
      await updateSchedule(scheduleModal.schedule.id, data);
    } else {
      await createSchedule(data);
    }

    setScheduleModal(null);
    await refresh();
  };

  const handleSaveFault = async (data) => {
    await createFault(data);

    setFaultModal(false);
    await refresh();
  };

  const handleFaultStatus = async (fault, status) => {
    try {
      await updateFaultStatus(fault.id, status);
      await refresh();
    } catch (err) {
      console.error("Failed to update fault status:", err);
      setError(err.serverMessage || t("maintenance.faultStatusError"));
    }
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;

    try {
      if (deleteTarget.kind === "job") {
        await deleteRecord(deleteTarget.id);
      } else if (deleteTarget.kind === "schedule") {
        await deleteSchedule(deleteTarget.id);
      } else {
        await deleteFault(deleteTarget.id);
      }

      await refresh();
    } catch (err) {
      console.error("Failed to delete:", err);
      setError(err.serverMessage || t("maintenance.deleteError"));
    } finally {
      setDeleteTarget(null);
    }
  };

  const openJobFromFault = (fault) => {
    setJobModal({
      job: null,
      preset: {
        generatorId: fault.generatorId,
        faultId: fault.id,
        type: "Repair",
        description: fault.code
          ? `${fault.code} — ${fault.description}`
          : fault.description,
      },
    });
  };

  const openJobFromSchedule = (schedule) => {
    setJobModal({
      job: null,
      preset: {
        generatorId: schedule.generatorId,
        scheduleId: schedule.id,
        type: schedule.type,
        description: schedule.description || "",
      },
    });
  };

  return (
    <div className="subscribers-layout">
      <Navbar />

      <main className="subscribers-page">
        <div className="subscribers-header">
          <div>
            <h2>{t("maintenance.title")}</h2>

            <p>{t("maintenance.subtitle")}</p>
          </div>

          <div className="row-actions">
            <button
              className="secondary-button"
              onClick={() => setFaultModal(true)}
            >
              {t("maintenance.reportFault")}
            </button>

            <button
              className="primary-button"
              onClick={() => setJobModal({ job: null, preset: null })}
            >
              {t("maintenance.addJob")}
            </button>
          </div>
        </div>

        {error && <div className="subscribers-error">{error}</div>}

        {loading ? (
          <div className="subscribers-empty">{t("maintenance.loading")}</div>
        ) : (
          <>
            <MaintenanceKpis overview={overview} t={t} />

            <div className="maintenance-toolbar">
              <div className="view-tabs">
                {TABS.map((name) => (
                  <button
                    key={name}
                    className={tab === name ? "view-tab active" : "view-tab"}
                    onClick={() => setTab(name)}
                  >
                    {t(`maintenance.tab${name[0].toUpperCase()}${name.slice(1)}`)}
                  </button>
                ))}
              </div>

              <div className="maintenance-filters">
                <select
                  value={generatorFilter}
                  onChange={(e) => setGeneratorFilter(e.target.value)}
                >
                  <option value="">{t("maintenance.allGenerators")}</option>

                  {generators.map((generator) => (
                    <option key={generator.id} value={generator.id}>
                      {generator.name}
                    </option>
                  ))}
                </select>

                {tab === "jobs" && (
                  <select
                    value={statusFilter}
                    onChange={(e) => setStatusFilter(e.target.value)}
                  >
                    <option value="">{t("maintenance.allStatuses")}</option>

                    {JOB_STATUSES.map((status) => (
                      <option key={status} value={status}>
                        {t(`maintenance.jobStatuses.${status}`)}
                      </option>
                    ))}
                  </select>
                )}
              </div>
            </div>

            {tab === "overview" && (
              <OverviewTab
                rows={(overview?.generators ?? []).filter(
                  (row) =>
                    generatorId === null || row.generatorId === generatorId,
                )}
                t={t}
              />
            )}

            {tab === "jobs" && (
              <JobsTab
                jobs={visibleJobs}
                onEdit={(job) => setJobModal({ job, preset: null })}
                onComplete={setCompleteTarget}
                onDocuments={setDocumentsTarget}
                onDelete={(job) =>
                  setDeleteTarget({
                    kind: "job",
                    id: job.id,
                    name: `${t(`maintenance.types.${job.type}`)} — ${job.generatorName}`,
                  })
                }
                t={t}
              />
            )}

            {tab === "schedules" && (
              <SchedulesTab
                schedules={visibleSchedules}
                onAdd={() => setScheduleModal({ schedule: null })}
                onEdit={(schedule) => setScheduleModal({ schedule })}
                onRaiseJob={openJobFromSchedule}
                onDelete={(schedule) =>
                  setDeleteTarget({
                    kind: "schedule",
                    id: schedule.id,
                    name: `${t(`maintenance.types.${schedule.type}`)} — ${schedule.generatorName}`,
                  })
                }
                t={t}
              />
            )}

            {tab === "faults" && (
              <FaultsTab
                faults={visibleFaults}
                onStatus={handleFaultStatus}
                onRaiseJob={openJobFromFault}
                onDelete={(fault) =>
                  setDeleteTarget({
                    kind: "fault",
                    id: fault.id,
                    name: fault.code || fault.description,
                  })
                }
                t={t}
              />
            )}

            {tab === "technicians" && (
              <TechniciansTab technicians={technicians} t={t} />
            )}
          </>
        )}

        {jobModal && (
          <JobModal
            job={jobModal.job}
            preset={jobModal.preset}
            generators={generators}
            technicians={technicians}
            schedules={schedules}
            faults={faults}
            onClose={() => setJobModal(null)}
            onSave={handleSaveJob}
            t={t}
          />
        )}

        {completeTarget && (
          <CompleteJobModal
            job={completeTarget}
            onClose={() => setCompleteTarget(null)}
            onSave={handleCompleteJob}
            t={t}
          />
        )}

        {documentsTarget && (
          <DocumentsModal
            job={documentsTarget}
            onClose={() => setDocumentsTarget(null)}
            onChanged={refresh}
            t={t}
          />
        )}

        {scheduleModal && (
          <ScheduleModal
            schedule={scheduleModal.schedule}
            generators={generators}
            onClose={() => setScheduleModal(null)}
            onSave={handleSaveSchedule}
            t={t}
          />
        )}

        {faultModal && (
          <FaultModal
            generators={generators}
            onClose={() => setFaultModal(false)}
            onSave={handleSaveFault}
            t={t}
          />
        )}

        {deleteTarget && (
          <ConfirmDialog
            title={t(`maintenance.delete.${deleteTarget.kind}Title`)}
            message={t(`maintenance.delete.${deleteTarget.kind}Message`, {
              name: deleteTarget.name,
            })}
            confirmLabel={t("common.delete")}
            onConfirm={handleDelete}
            onCancel={() => setDeleteTarget(null)}
            t={t}
          />
        )}
      </main>
    </div>
  );
}

function DueBadge({ state, t }) {
  return (
    <span className={`status-badge due-${state}`}>
      {t(`maintenance.dueStates.${state}`)}
    </span>
  );
}

function MaintenanceKpis({ overview, t }) {
  if (!overview) return null;

  const tiles = [
    {
      key: "overdue",
      label: t("maintenance.kpiOverdue"),
      value: overview.overdueCount,
      tone: overview.overdueCount > 0 ? "danger" : null,
    },
    {
      key: "dueSoon",
      label: t("maintenance.kpiDueSoon"),
      value: overview.dueSoonCount,
      tone: overview.dueSoonCount > 0 ? "warn" : null,
    },
    {
      key: "faults",
      label: t("maintenance.kpiOpenFaults"),
      value: overview.openFaultCount,
      tone: overview.openFaultCount > 0 ? "danger" : null,
    },
    {
      key: "open",
      label: t("maintenance.kpiOpenJobs"),
      value: overview.scheduledJobCount + overview.inProgressJobCount,
      note: t("maintenance.kpiInProgress", {
        count: overview.inProgressJobCount,
      }),
    },
    {
      key: "month",
      label: t("maintenance.kpiCostThisMonth"),
      value: formatNumber(overview.costThisMonth),
      note: t("maintenance.kpiCompletedThisMonth", {
        count: overview.completedThisMonthCount,
      }),
    },
    {
      key: "ytd",
      label: t("maintenance.kpiCostYearToDate"),
      value: formatNumber(overview.costYearToDate),
    },
  ];

  return (
    <div className="generator-summary maintenance-kpis">
      {tiles.map((tile) => (
        <div key={tile.key} className="summary-tile">
          <span className="summary-tile-label">{tile.label}</span>

          <strong
            className={`summary-tile-value${tile.tone ? ` kpi-${tile.tone}` : ""}`}
          >
            {tile.value}
          </strong>

          {tile.note && (
            <span className="summary-tile-note">{tile.note}</span>
          )}
        </div>
      ))}
    </div>
  );
}

function OverviewTab({ rows, t }) {
  if (rows.length === 0) {
    return <div className="subscribers-empty">{t("maintenance.noGenerators")}</div>;
  }

  return (
    <div className="subscribers-table-wrap">
      <table className="subscribers-table">
        <thead>
          <tr>
            <th>{t("maintenance.generator")}</th>
            <th>{t("maintenance.runHours")}</th>
            <th>{t("maintenance.sinceLastService")}</th>
            <th>{t("maintenance.nextService")}</th>
            <th>{t("maintenance.due")}</th>
            <th>{t("maintenance.openFaults")}</th>
            <th>{t("maintenance.openJobs")}</th>
            <th>{t("maintenance.totalCost")}</th>
          </tr>
        </thead>

        <tbody>
          {rows.map((row) => (
            <tr key={row.generatorId}>
              <td>
                <div className="maintenance-generator-cell">
                  <strong>{row.generatorName}</strong>

                  <span className={`status-badge op-status-${row.generatorStatus}`}>
                    {t(`generators.statuses.${row.generatorStatus}`)}
                  </span>
                </div>
              </td>

              <td className="numeric-cell">{formatHours(row.totalRunHours)}</td>

              <td className="numeric-cell">
                {formatHours(row.hoursSinceLastService)}

                {row.lastServiceDate && (
                  <small className="cell-note">
                    {formatDate(row.lastServiceDate)}
                  </small>
                )}
              </td>

              <td className="numeric-cell">
                {row.nextServiceDate || row.nextServiceHours != null ? (
                  <>
                    {row.nextServiceDate ? formatDate(row.nextServiceDate) : "—"}

                    {row.nextServiceHours != null && (
                      <small className="cell-note">
                        {t("maintenance.atHours", {
                          hours: formatNumber(row.nextServiceHours, 1),
                        })}
                      </small>
                    )}
                  </>
                ) : (
                  t("maintenance.noSchedule")
                )}
              </td>

              <td>
                <DueBadge state={row.dueState} t={t} />
              </td>

              <td className="numeric-cell">{row.openFaultCount}</td>
              <td className="numeric-cell">{row.openJobCount}</td>
              <td className="numeric-cell">
                {formatNumber(row.totalMaintenanceCost)}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function JobsTab({ jobs, onEdit, onComplete, onDocuments, onDelete, t }) {
  if (jobs.length === 0) {
    return <div className="subscribers-empty">{t("maintenance.noJobs")}</div>;
  }

  return (
    <div className="subscribers-table-wrap">
      <table className="subscribers-table">
        <thead>
          <tr>
            <th>{t("maintenance.scheduledDate")}</th>
            <th>{t("maintenance.generator")}</th>
            <th>{t("maintenance.type")}</th>
            <th>{t("common.status")}</th>
            <th>{t("maintenance.technician")}</th>
            <th>{t("maintenance.cost")}</th>
            <th>{t("common.actions")}</th>
          </tr>
        </thead>

        <tbody>
          {jobs.map((job) => (
            <tr key={job.id}>
              <td>
                {formatDate(job.scheduledDate)}

                {job.completedDate && (
                  <small className="cell-note">
                    {t("maintenance.completedOn", {
                      date: formatDate(job.completedDate),
                    })}
                  </small>
                )}
              </td>

              <td>{job.generatorName}</td>

              <td>
                {t(`maintenance.types.${job.type}`)}

                {job.faultId && (
                  <small className="cell-note">
                    {t("maintenance.fromFault", {
                      code: job.faultCode || `#${job.faultId}`,
                    })}
                  </small>
                )}
              </td>

              <td>
                <span className={`status-badge job-${job.status}`}>
                  {t(`maintenance.jobStatuses.${job.status}`)}
                </span>
              </td>

              <td>{job.technicianName || t("maintenance.unassigned")}</td>

              <td className="numeric-cell">
                {formatNumber(job.totalCost)}

                {job.partsCost > 0 && (
                  <small className="cell-note">
                    {t("maintenance.partsCost", {
                      cost: formatNumber(job.partsCost),
                    })}
                  </small>
                )}
              </td>

              <td>
                <div className="row-actions">
                  {job.status !== "Completed" && job.status !== "Cancelled" && (
                    <button
                      className="icon-action"
                      title={t("maintenance.complete")}
                      onClick={() => onComplete(job)}
                    >
                      ✓
                    </button>
                  )}

                  <button
                    className="icon-action"
                    title={t("common.edit")}
                    onClick={() => onEdit(job)}
                  >
                    ✎
                  </button>

                  <button
                    className="icon-action"
                    title={t("maintenance.documents")}
                    onClick={() => onDocuments(job)}
                  >
                    ▤
                    {job.documents.length > 0 && (
                      <span className="action-count">
                        {job.documents.length}
                      </span>
                    )}
                  </button>

                  {job.status !== "Completed" && (
                    <button
                      className="icon-action icon-action-danger"
                      title={t("common.delete")}
                      onClick={() => onDelete(job)}
                    >
                      ✕
                    </button>
                  )}
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function SchedulesTab({ schedules, onAdd, onEdit, onRaiseJob, onDelete, t }) {
  return (
    <>
      <div className="generator-tab-toolbar">
        <button className="primary-button" onClick={onAdd}>
          {t("maintenance.addSchedule")}
        </button>
      </div>

      {schedules.length === 0 ? (
        <div className="subscribers-empty">
          {t("maintenance.noSchedules")}
        </div>
      ) : (
        <div className="subscribers-table-wrap">
          <table className="subscribers-table">
            <thead>
              <tr>
                <th>{t("maintenance.generator")}</th>
                <th>{t("maintenance.type")}</th>
                <th>{t("maintenance.interval")}</th>
                <th>{t("maintenance.lastService")}</th>
                <th>{t("maintenance.nextDue")}</th>
                <th>{t("maintenance.due")}</th>
                <th>{t("common.actions")}</th>
              </tr>
            </thead>

            <tbody>
              {schedules.map((schedule) => (
                <tr key={schedule.id} className={schedule.isActive ? "" : "row-muted"}>
                  <td>{schedule.generatorName}</td>

                  <td>
                    {t(`maintenance.types.${schedule.type}`)}

                    {!schedule.isActive && (
                      <small className="cell-note">
                        {t("common.inactive")}
                      </small>
                    )}
                  </td>

                  <td>{describeInterval(schedule, t)}</td>

                  <td className="numeric-cell">
                    {formatDate(schedule.lastServiceDate)}

                    {schedule.lastServiceHours != null && (
                      <small className="cell-note">
                        {t("maintenance.atHours", {
                          hours: formatNumber(schedule.lastServiceHours, 1),
                        })}
                      </small>
                    )}
                  </td>

                  <td className="numeric-cell">
                    {formatDate(schedule.nextDueDate)}

                    {schedule.nextDueHours != null && (
                      <small className="cell-note">
                        {t("maintenance.atHours", {
                          hours: formatNumber(schedule.nextDueHours, 1),
                        })}
                      </small>
                    )}
                  </td>

                  <td>
                    <DueBadge state={schedule.dueState} t={t} />

                    {schedule.hoursUntilDue != null && (
                      <small className="cell-note">
                        {t("maintenance.hoursLeft", {
                          hours: formatNumber(schedule.hoursUntilDue, 1),
                        })}
                      </small>
                    )}
                  </td>

                  <td>
                    <div className="row-actions">
                      <button
                        className="icon-action"
                        title={t("maintenance.raiseJob")}
                        onClick={() => onRaiseJob(schedule)}
                      >
                        ＋
                      </button>

                      <button
                        className="icon-action"
                        title={t("common.edit")}
                        onClick={() => onEdit(schedule)}
                      >
                        ✎
                      </button>

                      <button
                        className="icon-action icon-action-danger"
                        title={t("common.delete")}
                        onClick={() => onDelete(schedule)}
                      >
                        ✕
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  );
}

function FaultsTab({ faults, onStatus, onRaiseJob, onDelete, t }) {
  if (faults.length === 0) {
    return <div className="subscribers-empty">{t("maintenance.noFaults")}</div>;
  }

  return (
    <div className="subscribers-table-wrap">
      <table className="subscribers-table">
        <thead>
          <tr>
            <th>{t("maintenance.detectedAt")}</th>
            <th>{t("maintenance.generator")}</th>
            <th>{t("maintenance.faultCode")}</th>
            <th>{t("maintenance.description")}</th>
            <th>{t("maintenance.severity")}</th>
            <th>{t("common.status")}</th>
            <th>{t("common.actions")}</th>
          </tr>
        </thead>

        <tbody>
          {faults.map((fault) => (
            <tr key={fault.id}>
              <td>{formatDate(fault.detectedAt)}</td>

              <td>{fault.generatorName}</td>

              <td>{fault.code || "—"}</td>

              <td className="log-notes">
                {fault.description}

                {fault.recordCount > 0 && (
                  <small className="cell-note">
                    {t("maintenance.jobsRaised", { count: fault.recordCount })}
                  </small>
                )}
              </td>

              <td>
                <span className={`status-badge severity-${fault.severity}`}>
                  {t(`maintenance.severities.${fault.severity}`)}
                </span>
              </td>

              <td>
                <span className={`status-badge fault-${fault.status}`}>
                  {t(`maintenance.faultStatuses.${fault.status}`)}
                </span>
              </td>

              <td>
                <div className="row-actions">
                  <button
                    className="icon-action"
                    title={t("maintenance.raiseJob")}
                    onClick={() => onRaiseJob(fault)}
                  >
                    ＋
                  </button>

                  {fault.status === "Open" && (
                    <button
                      className="icon-action"
                      title={t("maintenance.acknowledge")}
                      onClick={() => onStatus(fault, "Acknowledged")}
                    >
                      ◉
                    </button>
                  )}

                  {fault.status !== "Resolved" && (
                    <button
                      className="icon-action"
                      title={t("maintenance.resolve")}
                      onClick={() => onStatus(fault, "Resolved")}
                    >
                      ✓
                    </button>
                  )}

                  <button
                    className="icon-action icon-action-danger"
                    title={t("common.delete")}
                    onClick={() => onDelete(fault)}
                  >
                    ✕
                  </button>
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function TechniciansTab({ technicians, t }) {
  if (technicians.length === 0) {
    return (
      <div className="subscribers-empty">{t("maintenance.noTechnicians")}</div>
    );
  }

  return (
    <div className="subscribers-table-wrap">
      <table className="subscribers-table">
        <thead>
          <tr>
            <th>{t("common.fullName")}</th>
            <th>{t("common.email")}</th>
            <th>{t("maintenance.currentAssignments")}</th>
            <th>{t("maintenance.overdueAssignments")}</th>
            <th>{t("maintenance.completedJobs")}</th>
            <th>{t("maintenance.completedThisMonth")}</th>
            <th>{t("maintenance.lastCompleted")}</th>
          </tr>
        </thead>

        <tbody>
          {technicians.map((technician) => (
            <tr
              key={technician.technicianUserId}
              className={technician.isActive ? "" : "row-muted"}
            >
              <td>
                {technician.fullName}

                {!technician.isActive && (
                  <small className="cell-note">{t("common.inactive")}</small>
                )}
              </td>

              <td>{technician.email}</td>

              <td className="numeric-cell">{technician.currentAssignments}</td>

              <td className="numeric-cell">
                {technician.overdueAssignments > 0 ? (
                  <span className="kpi-danger">
                    {technician.overdueAssignments}
                  </span>
                ) : (
                  0
                )}
              </td>

              <td className="numeric-cell">{technician.completedJobs}</td>

              <td className="numeric-cell">{technician.completedThisMonth}</td>

              <td>{formatDate(technician.lastCompletedDate)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function PartsEditor({ parts, onChange, t }) {
  const updatePart = (index, patch) => {
    onChange(parts.map((part, i) => (i === index ? { ...part, ...patch } : part)));
  };

  const total = parts.reduce(
    (sum, part) => sum + Number(part.quantity || 0) * Number(part.unitCost || 0),
    0,
  );

  return (
    <div className="parts-editor">
      <div className="parts-editor-head">
        <label>{t("maintenance.parts")}</label>

        <button
          type="button"
          className="secondary-button small"
          onClick={() =>
            onChange([
              ...parts,
              {
                key: crypto.randomUUID(),
                category: "Other",
                name: "",
                quantity: "1",
                unitCost: "0",
              },
            ])
          }
        >
          {t("maintenance.addPart")}
        </button>
      </div>

      {parts.length === 0 ? (
        <p className="form-hint">{t("maintenance.noParts")}</p>
      ) : (
        <>
          {parts.map((part, index) => (
            <div key={part.key} className="part-row">
              <select
                value={part.category}
                onChange={(e) => updatePart(index, { category: e.target.value })}
              >
                {PART_CATEGORIES.map((category) => (
                  <option key={category} value={category}>
                    {t(`maintenance.partCategories.${category}`)}
                  </option>
                ))}
              </select>

              <input
                type="text"
                value={part.name}
                onChange={(e) => updatePart(index, { name: e.target.value })}
                placeholder={t("maintenance.partNamePlaceholder")}
                maxLength={120}
                required
              />

              <input
                type="number"
                min="0.01"
                step="0.01"
                value={part.quantity}
                onChange={(e) => updatePart(index, { quantity: e.target.value })}
                placeholder={t("maintenance.quantity")}
                required
              />

              <input
                type="number"
                min="0"
                step="0.01"
                value={part.unitCost}
                onChange={(e) => updatePart(index, { unitCost: e.target.value })}
                placeholder={t("maintenance.unitCost")}
                required
              />

              <button
                type="button"
                className="icon-action icon-action-danger"
                title={t("common.delete")}
                onClick={() => onChange(parts.filter((_, i) => i !== index))}
              >
                ✕
              </button>
            </div>
          ))}

          <p className="parts-total">
            {t("maintenance.partsTotal", { cost: formatNumber(total) })}
          </p>
        </>
      )}
    </div>
  );
}

function JobModal({
  job,
  preset,
  generators,
  technicians,
  schedules,
  faults,
  onClose,
  onSave,
  t,
}) {
  const [generatorId, setGeneratorId] = useState(
    String(job?.generatorId ?? preset?.generatorId ?? generators[0]?.id ?? ""),
  );

  const [type, setType] = useState(job?.type || preset?.type || TYPES[0]);

  const [status, setStatus] = useState(job?.status || JOB_STATUSES[0]);

  const [scheduledDate, setScheduledDate] = useState(
    job ? apiDateToInput(job.scheduledDate) : todayInput(),
  );

  const [technicianUserId, setTechnicianUserId] = useState(
    job?.technicianUserId ? String(job.technicianUserId) : "",
  );

  const [scheduleId, setScheduleId] = useState(
    String(job?.scheduleId ?? preset?.scheduleId ?? ""),
  );

  const [faultId, setFaultId] = useState(
    String(job?.faultId ?? preset?.faultId ?? ""),
  );

  const [description, setDescription] = useState(
    job?.description || preset?.description || "",
  );

  const [notes, setNotes] = useState(job?.notes || "");

  const [laborCost, setLaborCost] = useState(String(job?.laborCost ?? 0));
  const [otherCost, setOtherCost] = useState(String(job?.otherCost ?? 0));

  const [parts, setParts] = useState(
    (job?.parts ?? []).map((part) => ({
      key: crypto.randomUUID(),
      category: part.category,
      name: part.name,
      quantity: String(part.quantity),
      unitCost: String(part.unitCost),
    })),
  );

  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState("");

  const selectedGeneratorId = generatorId === "" ? null : Number(generatorId);

  const generatorSchedules = schedules.filter(
    (schedule) => schedule.generatorId === selectedGeneratorId,
  );

  const generatorFaults = faults.filter(
    (fault) =>
      fault.generatorId === selectedGeneratorId && fault.status !== "Resolved",
  );

  const handleSubmit = async (e) => {
    e.preventDefault();

    setFormError("");
    setSaving(true);

    const payload = {
      type,
      scheduledDate: dateInputToApi(scheduledDate),
      technicianUserId:
        technicianUserId === "" ? null : Number(technicianUserId),
      description: description || null,
      notes: notes || null,
      laborCost: Number(laborCost),
      otherCost: Number(otherCost),
      parts: parts.map((part) => ({
        category: part.category,
        name: part.name,
        quantity: Number(part.quantity),
        unitCost: Number(part.unitCost),
      })),
    };

    try {
      await onSave(
        job
          ? { ...payload, status }
          : {
              ...payload,
              generatorId: Number(generatorId),
              scheduleId: scheduleId === "" ? null : Number(scheduleId),
              faultId: faultId === "" ? null : Number(faultId),
            },
      );
    } catch (err) {
      console.error(err);

      setFormError(err.serverMessage || t("maintenance.saveJobError"));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div
        className="modal-box building-modal"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="modal-header">
          <h3>
            {job ? t("maintenance.editJob") : t("maintenance.addJobTitle")}
          </h3>

          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit}>
          <div className="form-row">
            <div className="form-group">
              <label>{t("maintenance.generator")}</label>

              <select
                value={generatorId}
                onChange={(e) => {
                  setGeneratorId(e.target.value);
                  setScheduleId("");
                  setFaultId("");
                }}
                disabled={Boolean(job)}
                required
              >
                {generators.map((generator) => (
                  <option key={generator.id} value={generator.id}>
                    {generator.name}
                  </option>
                ))}
              </select>
            </div>

            <div className="form-group">
              <label>{t("maintenance.type")}</label>

              <select value={type} onChange={(e) => setType(e.target.value)}>
                {TYPES.map((option) => (
                  <option key={option} value={option}>
                    {t(`maintenance.types.${option}`)}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div className="form-row">
            <div className="form-group">
              <label>{t("maintenance.scheduledDate")}</label>

              <input
                type="date"
                value={scheduledDate}
                onChange={(e) => setScheduledDate(e.target.value)}
                required
              />
            </div>

            <div className="form-group">
              <label>{t("maintenance.technician")}</label>

              <select
                value={technicianUserId}
                onChange={(e) => setTechnicianUserId(e.target.value)}
              >
                <option value="">{t("maintenance.unassigned")}</option>

                {technicians
                  .filter((technician) => technician.isActive)
                  .map((technician) => (
                    <option
                      key={technician.technicianUserId}
                      value={technician.technicianUserId}
                    >
                      {technician.fullName}
                    </option>
                  ))}
              </select>
            </div>
          </div>

          {job && (
            <div className="form-group">
              <label>{t("common.status")}</label>

              <select
                value={status}
                onChange={(e) => setStatus(e.target.value)}
              >
                {JOB_STATUSES.filter(
                  // Completing here would skip rolling the schedule forward and
                  // resolving the linked fault, so that has to go through Complete.
                  (option) =>
                    option !== "Completed" || job.status === "Completed",
                ).map((option) => (
                  <option key={option} value={option}>
                    {t(`maintenance.jobStatuses.${option}`)}
                  </option>
                ))}
              </select>

              {job.status !== "Completed" && (
                <p className="form-hint">{t("maintenance.completeViaAction")}</p>
              )}
            </div>
          )}

          {!job && (
            <div className="form-row">
              <div className="form-group">
                <label>{t("maintenance.linkSchedule")}</label>

                <select
                  value={scheduleId}
                  onChange={(e) => setScheduleId(e.target.value)}
                >
                  <option value="">{t("maintenance.noLink")}</option>

                  {generatorSchedules.map((schedule) => (
                    <option key={schedule.id} value={schedule.id}>
                      {t(`maintenance.types.${schedule.type}`)} ·{" "}
                      {describeInterval(schedule, t)}
                    </option>
                  ))}
                </select>

                <p className="form-hint">{t("maintenance.linkScheduleHint")}</p>
              </div>

              <div className="form-group">
                <label>{t("maintenance.linkFault")}</label>

                <select
                  value={faultId}
                  onChange={(e) => setFaultId(e.target.value)}
                >
                  <option value="">{t("maintenance.noLink")}</option>

                  {generatorFaults.map((fault) => (
                    <option key={fault.id} value={fault.id}>
                      {[fault.code, fault.description].filter(Boolean).join(" — ")}
                    </option>
                  ))}
                </select>

                <p className="form-hint">{t("maintenance.linkFaultHint")}</p>
              </div>
            </div>
          )}

          <div className="form-group">
            <label>{t("maintenance.description")}</label>

            <input
              type="text"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder={t("maintenance.descriptionPlaceholder")}
              maxLength={500}
            />
          </div>

          <div className="form-row">
            <div className="form-group">
              <label>{t("maintenance.laborCost")}</label>

              <input
                type="number"
                min="0"
                step="0.01"
                value={laborCost}
                onChange={(e) => setLaborCost(e.target.value)}
                required
              />
            </div>

            <div className="form-group">
              <label>{t("maintenance.otherCost")}</label>

              <input
                type="number"
                min="0"
                step="0.01"
                value={otherCost}
                onChange={(e) => setOtherCost(e.target.value)}
                required
              />
            </div>
          </div>

          <PartsEditor parts={parts} onChange={setParts} t={t} />

          <div className="form-group">
            <label>{t("subscribers.notes")}</label>

            <textarea
              rows={2}
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              maxLength={1000}
            />
          </div>

          {formError && <div className="subscribers-error">{formError}</div>}

          <div className="modal-actions">
            <button type="button" className="secondary-button" onClick={onClose}>
              {t("common.cancel")}
            </button>

            <button type="submit" className="primary-button" disabled={saving}>
              {saving ? t("common.saving") : t("common.save")}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

function CompleteJobModal({ job, onClose, onSave, t }) {
  const [completedDate, setCompletedDate] = useState(todayInput());
  const [runHours, setRunHours] = useState("");
  const [notes, setNotes] = useState(job.notes || "");

  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState("");

  const handleSubmit = async (e) => {
    e.preventDefault();

    setFormError("");
    setSaving(true);

    try {
      await onSave({
        completedDate: dateInputToApi(completedDate),
        runHoursAtService: runHours === "" ? null : Number(runHours),
        notes: notes || null,
      });
    } catch (err) {
      console.error(err);

      setFormError(err.serverMessage || t("maintenance.completeError"));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-box" onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h3>{t("maintenance.completeTitle")}</h3>

          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit}>
          <p className="modal-message">
            {t("maintenance.completeMessage", {
              type: t(`maintenance.types.${job.type}`),
              generator: job.generatorName,
            })}
          </p>

          <div className="form-row">
            <div className="form-group">
              <label>{t("maintenance.completedDate")}</label>

              <input
                type="date"
                value={completedDate}
                max={todayInput()}
                onChange={(e) => setCompletedDate(e.target.value)}
                required
              />
            </div>

            <div className="form-group">
              <label>{t("maintenance.runHoursAtService")}</label>

              <input
                type="number"
                min="0"
                step="0.1"
                value={runHours}
                onChange={(e) => setRunHours(e.target.value)}
                placeholder={t("maintenance.runHoursPlaceholder")}
              />

              <p className="form-hint">{t("maintenance.runHoursHint")}</p>
            </div>
          </div>

          <div className="form-group">
            <label>{t("subscribers.notes")}</label>

            <textarea
              rows={3}
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              maxLength={1000}
            />
          </div>

          {formError && <div className="subscribers-error">{formError}</div>}

          <div className="modal-actions">
            <button type="button" className="secondary-button" onClick={onClose}>
              {t("common.cancel")}
            </button>

            <button type="submit" className="primary-button" disabled={saving}>
              {saving ? t("common.saving") : t("maintenance.complete")}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

function DocumentsModal({ job, onClose, onChanged, t }) {
  const [documents, setDocuments] = useState(job.documents);
  const [documentType, setDocumentType] = useState(DOCUMENT_TYPES[0]);

  const [busy, setBusy] = useState(false);
  const [formError, setFormError] = useState("");

  const handleUpload = async (e) => {
    const file = e.target.files?.[0];

    e.target.value = "";

    if (!file) return;

    setFormError("");
    setBusy(true);

    try {
      const uploaded = await uploadDocument(job.id, documentType, file);

      setDocuments((prev) => [uploaded, ...prev]);
      onChanged();
    } catch (err) {
      console.error(err);

      setFormError(err.serverMessage || t("maintenance.uploadError"));
    } finally {
      setBusy(false);
    }
  };

  const handleDelete = async (document) => {
    setFormError("");
    setBusy(true);

    try {
      await deleteDocument(job.id, document.id);

      setDocuments((prev) => prev.filter((d) => d.id !== document.id));
      onChanged();
    } catch (err) {
      console.error(err);

      setFormError(err.serverMessage || t("maintenance.deleteDocumentError"));
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-box" onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h3>{t("maintenance.documentsTitle")}</h3>

          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        <div className="document-upload">
          <select
            value={documentType}
            onChange={(e) => setDocumentType(e.target.value)}
          >
            {DOCUMENT_TYPES.map((option) => (
              <option key={option} value={option}>
                {t(`maintenance.documentTypes.${option}`)}
              </option>
            ))}
          </select>

          <label className="secondary-button file-button">
            {busy ? t("maintenance.uploading") : t("maintenance.chooseFile")}

            <input
              type="file"
              accept="image/png, image/jpeg, application/pdf"
              onChange={handleUpload}
              disabled={busy}
              hidden
            />
          </label>
        </div>

        <p className="form-hint">{t("maintenance.uploadHint")}</p>

        {formError && <div className="subscribers-error">{formError}</div>}

        {documents.length === 0 ? (
          <p className="modal-message">{t("maintenance.noDocuments")}</p>
        ) : (
          <ul className="document-list">
            {documents.map((document) => (
              <li key={document.id}>
                <a
                  href={`${ASSET_BASE_URL}${document.fileUrl}`}
                  target="_blank"
                  rel="noreferrer"
                >
                  {document.fileName}
                </a>

                <span className="document-meta">
                  {t(`maintenance.documentTypes.${document.documentType}`)} ·{" "}
                  {formatFileSize(document.sizeBytes)} ·{" "}
                  {formatDate(document.uploadedAt)}
                </span>

                <button
                  type="button"
                  className="icon-action icon-action-danger"
                  title={t("common.delete")}
                  onClick={() => handleDelete(document)}
                  disabled={busy}
                >
                  ✕
                </button>
              </li>
            ))}
          </ul>
        )}

        <div className="modal-actions">
          <button type="button" className="secondary-button" onClick={onClose}>
            {t("maintenance.close")}
          </button>
        </div>
      </div>
    </div>
  );
}

function ScheduleModal({ schedule, generators, onClose, onSave, t }) {
  const [generatorId, setGeneratorId] = useState(
    String(schedule?.generatorId ?? generators[0]?.id ?? ""),
  );

  const [type, setType] = useState(schedule?.type || TYPES[0]);

  const [description, setDescription] = useState(schedule?.description || "");

  const [intervalHours, setIntervalHours] = useState(
    schedule?.intervalHours == null ? "" : String(schedule.intervalHours),
  );

  const [intervalDays, setIntervalDays] = useState(
    schedule?.intervalDays == null ? "" : String(schedule.intervalDays),
  );

  const [lastServiceDate, setLastServiceDate] = useState(
    apiDateToInput(schedule?.lastServiceDate),
  );

  const [lastServiceHours, setLastServiceHours] = useState(
    schedule?.lastServiceHours == null ? "" : String(schedule.lastServiceHours),
  );

  const [isActive, setIsActive] = useState(schedule?.isActive ?? true);

  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState("");

  const handleSubmit = async (e) => {
    e.preventDefault();

    if (intervalHours === "" && intervalDays === "") {
      setFormError(t("maintenance.intervalRequired"));
      return;
    }

    setFormError("");
    setSaving(true);

    const payload = {
      type,
      description: description || null,
      intervalHours: intervalHours === "" ? null : Number(intervalHours),
      intervalDays: intervalDays === "" ? null : Number(intervalDays),
      lastServiceDate:
        lastServiceDate === "" ? null : dateInputToApi(lastServiceDate),
      lastServiceHours:
        lastServiceHours === "" ? null : Number(lastServiceHours),
    };

    try {
      await onSave(
        schedule
          ? { ...payload, isActive }
          : { ...payload, generatorId: Number(generatorId) },
      );
    } catch (err) {
      console.error(err);

      setFormError(err.serverMessage || t("maintenance.saveScheduleError"));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-box" onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h3>
            {schedule
              ? t("maintenance.editSchedule")
              : t("maintenance.addScheduleTitle")}
          </h3>

          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit}>
          <div className="form-row">
            <div className="form-group">
              <label>{t("maintenance.generator")}</label>

              <select
                value={generatorId}
                onChange={(e) => setGeneratorId(e.target.value)}
                disabled={Boolean(schedule)}
                required
              >
                {generators.map((generator) => (
                  <option key={generator.id} value={generator.id}>
                    {generator.name}
                  </option>
                ))}
              </select>
            </div>

            <div className="form-group">
              <label>{t("maintenance.type")}</label>

              <select value={type} onChange={(e) => setType(e.target.value)}>
                {TYPES.map((option) => (
                  <option key={option} value={option}>
                    {t(`maintenance.types.${option}`)}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div className="form-row">
            <div className="form-group">
              <label>{t("maintenance.intervalHours")}</label>

              <input
                type="number"
                min="1"
                step="1"
                value={intervalHours}
                onChange={(e) => setIntervalHours(e.target.value)}
                placeholder={t("maintenance.intervalHoursPlaceholder")}
              />
            </div>

            <div className="form-group">
              <label>{t("maintenance.intervalDays")}</label>

              <input
                type="number"
                min="1"
                step="1"
                value={intervalDays}
                onChange={(e) => setIntervalDays(e.target.value)}
                placeholder={t("maintenance.intervalDaysPlaceholder")}
              />
            </div>
          </div>

          <p className="form-hint">{t("maintenance.intervalHint")}</p>

          <div className="form-row">
            <div className="form-group">
              <label>{t("maintenance.lastServiceDate")}</label>

              <input
                type="date"
                value={lastServiceDate}
                max={todayInput()}
                onChange={(e) => setLastServiceDate(e.target.value)}
              />
            </div>

            <div className="form-group">
              <label>{t("maintenance.lastServiceHours")}</label>

              <input
                type="number"
                min="0"
                step="0.1"
                value={lastServiceHours}
                onChange={(e) => setLastServiceHours(e.target.value)}
              />
            </div>
          </div>

          <div className="form-group">
            <label>{t("maintenance.description")}</label>

            <input
              type="text"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              maxLength={500}
            />
          </div>

          {schedule && (
            <label className="checkbox-row">
              <input
                type="checkbox"
                checked={isActive}
                onChange={(e) => setIsActive(e.target.checked)}
              />

              <span>{t("maintenance.scheduleActive")}</span>
            </label>
          )}

          {formError && <div className="subscribers-error">{formError}</div>}

          <div className="modal-actions">
            <button type="button" className="secondary-button" onClick={onClose}>
              {t("common.cancel")}
            </button>

            <button type="submit" className="primary-button" disabled={saving}>
              {saving ? t("common.saving") : t("common.save")}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

function FaultModal({ generators, onClose, onSave, t }) {
  const [generatorId, setGeneratorId] = useState(
    String(generators[0]?.id ?? ""),
  );

  const [code, setCode] = useState("");
  const [description, setDescription] = useState("");
  const [severity, setSeverity] = useState(SEVERITIES[0]);
  const [detectedAt, setDetectedAt] = useState(todayInput());
  const [notes, setNotes] = useState("");

  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState("");

  const handleSubmit = async (e) => {
    e.preventDefault();

    setFormError("");
    setSaving(true);

    try {
      await onSave({
        generatorId: Number(generatorId),
        code: code || null,
        description,
        severity,
        detectedAt: dateInputToApi(detectedAt),
        notes: notes || null,
      });
    } catch (err) {
      console.error(err);

      setFormError(err.serverMessage || t("maintenance.saveFaultError"));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-box" onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h3>{t("maintenance.reportFaultTitle")}</h3>

          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit}>
          <div className="form-row">
            <div className="form-group">
              <label>{t("maintenance.generator")}</label>

              <select
                value={generatorId}
                onChange={(e) => setGeneratorId(e.target.value)}
                required
              >
                {generators.map((generator) => (
                  <option key={generator.id} value={generator.id}>
                    {generator.name}
                  </option>
                ))}
              </select>
            </div>

            <div className="form-group">
              <label>{t("maintenance.faultCode")}</label>

              <input
                type="text"
                value={code}
                onChange={(e) => setCode(e.target.value)}
                placeholder={t("maintenance.faultCodePlaceholder")}
                maxLength={40}
              />
            </div>
          </div>

          <div className="form-group">
            <label>{t("maintenance.description")}</label>

            <input
              type="text"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder={t("maintenance.faultDescriptionPlaceholder")}
              maxLength={500}
              required
            />
          </div>

          <div className="form-row">
            <div className="form-group">
              <label>{t("maintenance.severity")}</label>

              <select
                value={severity}
                onChange={(e) => setSeverity(e.target.value)}
              >
                {SEVERITIES.map((option) => (
                  <option key={option} value={option}>
                    {t(`maintenance.severities.${option}`)}
                  </option>
                ))}
              </select>
            </div>

            <div className="form-group">
              <label>{t("maintenance.detectedAt")}</label>

              <input
                type="date"
                value={detectedAt}
                max={todayInput()}
                onChange={(e) => setDetectedAt(e.target.value)}
                required
              />
            </div>
          </div>

          <div className="form-group">
            <label>{t("subscribers.notes")}</label>

            <textarea
              rows={2}
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              maxLength={1000}
            />
          </div>

          {formError && <div className="subscribers-error">{formError}</div>}

          <div className="modal-actions">
            <button type="button" className="secondary-button" onClick={onClose}>
              {t("common.cancel")}
            </button>

            <button type="submit" className="primary-button" disabled={saving}>
              {saving ? t("common.saving") : t("maintenance.reportFault")}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

export default Maintenance;
