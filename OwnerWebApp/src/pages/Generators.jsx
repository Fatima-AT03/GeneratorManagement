import { useEffect, useState } from "react";
import {
  getGenerators,
  getGenerator,
  createGenerator,
  updateGenerator,
  deleteGenerator,
  toggleGeneratorStatus,
  getFuelLogs,
  addFuelLog,
  getReadings,
  addReading,
} from "../services/generators/api";
import { getBuildingOptions } from "../services/subscribers/api";

import Navbar from "../components/Navbar";
import ConfirmDialog from "../components/ConfirmDialog";
import Meter from "../components/charts/Meter";
import { useLanguage } from "../context/useLanguage";
import "../styles/subscribers.css";
import "../styles/charts.css";
import "../styles/generators.css";

const STATUSES = ["Running", "Standby", "Maintenance", "OutOfService"];
const PHASES = ["SinglePhase", "ThreePhase"];
const OIL_STATUSES = ["Good", "Low", "ChangeDue"];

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

const newestFirst = (a, b) =>
  parseApiDate(b.date) - parseApiDate(a.date) || b.id - a.id;

function describeGenerator(generator, t) {
  return (
    [generator.buildingName, generator.brandModel].filter(Boolean).join(" · ") ||
    t("subscribers.noBuilding")
  );
}

function Generators() {
  const { t } = useLanguage();

  const [generators, setGenerators] = useState([]);
  const [buildingOptions, setBuildingOptions] = useState([]);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const [search, setSearch] = useState("");

  const [selectedId, setSelectedId] = useState(null);

  const [modalMode, setModalMode] = useState(null);
  const [activeGenerator, setActiveGenerator] = useState(null);

  const [deleteTarget, setDeleteTarget] = useState(null);

  useEffect(() => {
    let cancelled = false;

    const loadData = async () => {
      try {
        const [generatorData, optionData] = await Promise.all([
          getGenerators(),
          getBuildingOptions(),
        ]);

        if (cancelled) return;

        setGenerators(generatorData);
        setBuildingOptions(optionData);
      } catch (err) {
        console.error("Failed to load generators:", err);
        if (!cancelled) setError(t("generators.loadError"));
      } finally {
        if (!cancelled) setLoading(false);
      }
    };

    loadData();

    return () => {
      cancelled = true;
    };
  }, [t]);

  const replaceGenerator = (updated) => {
    setGenerators((prev) =>
      prev.map((g) => (g.id === updated.id ? updated : g)),
    );
  };

  const refreshGenerator = async (id) => {
    try {
      replaceGenerator(await getGenerator(id));
    } catch (err) {
      console.error("Failed to refresh generator:", err);
    }
  };

  const openGenerator = (generator) => {
    setSelectedId(generator.id);
    setError("");
  };

  const closeGenerator = () => {
    setSelectedId(null);
    setError("");
  };

  const openAddModal = () => {
    setActiveGenerator(null);
    setModalMode("add");
  };

  const openEditModal = (generator) => {
    setActiveGenerator(generator);
    setModalMode("edit");
  };

  const closeModal = () => {
    setModalMode(null);
    setActiveGenerator(null);
  };

  const handleSave = async (formData) => {
    if (modalMode === "edit") {
      replaceGenerator(await updateGenerator(activeGenerator.id, formData));
    } else {
      const created = await createGenerator(formData);

      setGenerators((prev) =>
        [...prev, created].sort((a, b) => a.name.localeCompare(b.name)),
      );
    }

    closeModal();
  };

  const handleToggleStatus = async (generator) => {
    const nextStatus = !generator.isActive;

    replaceGenerator({ ...generator, isActive: nextStatus });

    try {
      replaceGenerator(await toggleGeneratorStatus(generator.id, nextStatus));
    } catch (err) {
      console.error("Failed to update generator status:", err);

      replaceGenerator(generator);
      setError(t("generators.statusError"));
    }
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;

    try {
      await deleteGenerator(deleteTarget.id);

      setGenerators((prev) => prev.filter((g) => g.id !== deleteTarget.id));

      if (selectedId === deleteTarget.id) {
        setSelectedId(null);
      }
    } catch (err) {
      console.error("Failed to delete generator:", err);

      setError(err.serverMessage || t("generators.deleteError"));
    } finally {
      setDeleteTarget(null);
    }
  };

  const filteredGenerators = generators.filter((g) => {
    const q = search.trim().toLowerCase();

    return (
      !q ||
      g.name?.toLowerCase().includes(q) ||
      g.buildingName?.toLowerCase().includes(q) ||
      g.brandModel?.toLowerCase().includes(q) ||
      g.controllerModel?.toLowerCase().includes(q)
    );
  });

  const selectedGenerator = generators.find((g) => g.id === selectedId);

  return (
    <div className="subscribers-layout">
      <Navbar />

      <main className="subscribers-page">
        {selectedGenerator ? (
          <GeneratorDetail
            key={selectedGenerator.id}
            generator={selectedGenerator}
            error={error}
            onBack={closeGenerator}
            onEdit={openEditModal}
            onToggleStatus={handleToggleStatus}
            onDelete={setDeleteTarget}
            onLogAdded={() => refreshGenerator(selectedGenerator.id)}
            t={t}
          />
        ) : (
          <>
            <div className="subscribers-header">
              <div>
                <h2>{t("generators.title")}</h2>

                <p>{t("generators.subtitle")}</p>
              </div>

              <button className="primary-button" onClick={openAddModal}>
                {t("generators.addGenerator")}
              </button>
            </div>

            {generators.length > 0 && (
              <div className="subscribers-toolbar">
                <input
                  type="text"
                  className="subscribers-search"
                  placeholder={t("generators.searchPlaceholder")}
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                />
              </div>
            )}

            {error && <div className="subscribers-error">{error}</div>}

            {loading ? (
              <div className="subscribers-empty">{t("generators.loading")}</div>
            ) : generators.length === 0 ? (
              <div className="buildings-empty">
                <div className="empty-building-icon">⚡</div>

                <h3>{t("generators.noneYet")}</h3>

                <p>{t("generators.noneYetHint")}</p>

                <button className="primary-button" onClick={openAddModal}>
                  {t("generators.addGenerator")}
                </button>
              </div>
            ) : filteredGenerators.length === 0 ? (
              <div className="subscribers-empty">
                {t("generators.noneMatch")}
              </div>
            ) : (
              <div className="generators-grid">
                {filteredGenerators.map((generator) => (
                  <GeneratorCard
                    key={generator.id}
                    generator={generator}
                    onOpen={() => openGenerator(generator)}
                    onEdit={openEditModal}
                    onToggleStatus={handleToggleStatus}
                    onDelete={setDeleteTarget}
                    t={t}
                  />
                ))}
              </div>
            )}
          </>
        )}

        {modalMode && (
          <GeneratorModal
            mode={modalMode}
            generator={activeGenerator}
            buildings={buildingOptions}
            onClose={closeModal}
            onSave={handleSave}
            t={t}
          />
        )}

        {deleteTarget && (
          <ConfirmDialog
            title={t("generators.deleteTitle")}
            message={t("generators.deleteMessage", { name: deleteTarget.name })}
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

function StatusBadge({ status, t }) {
  return (
    <span className={`status-badge op-status-${status}`}>
      {t(`generators.statuses.${status}`)}
    </span>
  );
}

function GeneratorActions({ generator, onEdit, onToggleStatus, onDelete, t }) {
  return (
    <>
      <button
        className="icon-action"
        title={t("common.edit")}
        onClick={() => onEdit(generator)}
      >
        ✎
      </button>

      <button
        className="icon-action"
        title={generator.isActive ? t("common.deactivate") : t("common.activate")}
        onClick={() => onToggleStatus(generator)}
      >
        ⏻
      </button>

      <button
        className="icon-action icon-action-danger"
        title={t("common.delete")}
        onClick={() => onDelete(generator)}
      >
        ✕
      </button>
    </>
  );
}

function CapacityMeter({ generator, t }) {
  return (
    <>
      <Meter
        label={t("generators.ampsUsed")}
        value={generator.ampsAllocated}
        total={generator.totalAmpsAvailable}
      />

      <div className="generator-capacity-foot">
        <span>
          {t("generators.ampsLeft", {
            amps: formatNumber(generator.ampsRemaining),
          })}
        </span>

        <span>
          {t("generators.subscribersCount", {
            count: generator.activeSubscriberCount,
          })}
        </span>
      </div>
    </>
  );
}

function GeneratorCard({ generator, onOpen, onEdit, onToggleStatus, onDelete, t }) {
  const fuel = generator.latestFuelLog;
  const reading = generator.latestReading;

  return (
    <div className="generator-card">
      <div className="generator-card-header">
        <div className="building-icon">⚡</div>

        <div className="generator-badges">
          <StatusBadge status={generator.status} t={t} />

          {!generator.isActive && (
            <span className="status-badge status-inactive">
              {t("common.inactive")}
            </span>
          )}
        </div>
      </div>

      <h3>{generator.name}</h3>

      <p className="generator-meta">{describeGenerator(generator, t)}</p>

      <p className="generator-specs">
        {formatNumber(generator.capacityKva)} kVA ·{" "}
        {t(`generators.phases.${generator.phaseType}`)}
      </p>

      <div className="generator-capacity">
        <CapacityMeter generator={generator} t={t} />
      </div>

      <div className="generator-snapshot">
        <div>
          <span>{t("generators.lastFuel")}</span>

          <strong>
            {fuel
              ? `${formatNumber(fuel.litersAdded)} L`
              : t("generators.never")}
          </strong>

          {fuel && <small>{formatDate(fuel.date)}</small>}
        </div>

        <div>
          <span>{t("generators.lastReading")}</span>

          <strong>
            {reading
              ? `${formatNumber(reading.runHours, 1)} h`
              : t("generators.never")}
          </strong>

          {reading && (
            <small>
              {t(`generators.oil.${reading.oilStatus}`)} ·{" "}
              {formatDate(reading.date)}
            </small>
          )}
        </div>
      </div>

      <div className="building-card-actions">
        <button className="secondary-button" onClick={onOpen}>
          {t("generators.details")}
        </button>

        <GeneratorActions
          generator={generator}
          onEdit={onEdit}
          onToggleStatus={onToggleStatus}
          onDelete={onDelete}
          t={t}
        />
      </div>
    </div>
  );
}

function GeneratorDetail({
  generator,
  error,
  onBack,
  onEdit,
  onToggleStatus,
  onDelete,
  onLogAdded,
  t,
}) {
  const [activeTab, setActiveTab] = useState("fuel");

  const [fuelLogs, setFuelLogs] = useState([]);
  const [readings, setReadings] = useState([]);

  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState("");

  const [modal, setModal] = useState(null);

  useEffect(() => {
    let cancelled = false;

    const loadLogs = async () => {
      try {
        const [fuelData, readingData] = await Promise.all([
          getFuelLogs(generator.id),
          getReadings(generator.id),
        ]);

        if (cancelled) return;

        setFuelLogs(fuelData);
        setReadings(readingData);
      } catch (err) {
        console.error("Failed to load fuel and readings:", err);
        if (!cancelled) setLoadError(t("generators.loadLogsError"));
      } finally {
        if (!cancelled) setLoading(false);
      }
    };

    loadLogs();

    return () => {
      cancelled = true;
    };
  }, [generator.id, t]);

  const handleAddFuel = async (data) => {
    const log = await addFuelLog(generator.id, data);

    setFuelLogs((prev) => [log, ...prev].sort(newestFirst));
    setModal(null);
    onLogAdded();
  };

  const handleAddReading = async (data) => {
    const log = await addReading(generator.id, data);

    setReadings((prev) => [log, ...prev].sort(newestFirst));
    setModal(null);
    onLogAdded();
  };

  const totalLiters = fuelLogs.reduce((sum, log) => sum + log.litersAdded, 0);
  const totalCost = fuelLogs.reduce((sum, log) => sum + (log.cost ?? 0), 0);
  const hasCost = fuelLogs.some((log) => log.cost != null);

  const fuel = generator.latestFuelLog;
  const reading = generator.latestReading;

  return (
    <>
      <div className="subscribers-header">
        <div>
          <button type="button" className="generator-back" onClick={onBack}>
            {t("generators.backToGenerators")}
          </button>

          <h2 className="generator-title">
            {generator.name}

            <StatusBadge status={generator.status} t={t} />

            {!generator.isActive && (
              <span className="status-badge status-inactive">
                {t("common.inactive")}
              </span>
            )}
          </h2>

          <p>{describeGenerator(generator, t)}</p>
        </div>

        <div className="row-actions">
          <GeneratorActions
            generator={generator}
            onEdit={onEdit}
            onToggleStatus={onToggleStatus}
            onDelete={onDelete}
            t={t}
          />
        </div>
      </div>

      {error && <div className="subscribers-error">{error}</div>}

      <div className="generator-summary">
        <div className="summary-tile">
          <CapacityMeter generator={generator} t={t} />
        </div>

        <div className="summary-tile">
          <span className="summary-tile-label">{t("generators.lastFuel")}</span>

          <strong className="summary-tile-value">
            {fuel ? `${formatNumber(fuel.litersAdded)} L` : t("generators.never")}
          </strong>

          {fuel && (
            <span className="summary-tile-note">{formatDate(fuel.date)}</span>
          )}
        </div>

        <div className="summary-tile">
          <span className="summary-tile-label">
            {t("generators.lastReading")}
          </span>

          <strong className="summary-tile-value">
            {reading
              ? `${formatNumber(reading.runHours, 1)} h`
              : t("generators.never")}
          </strong>

          {reading && (
            <span className="summary-tile-note">
              {t(`generators.oil.${reading.oilStatus}`)} ·{" "}
              {formatDate(reading.date)}
            </span>
          )}
        </div>

        <div className="summary-tile">
          <span className="summary-tile-label">{t("generators.specs")}</span>

          <strong className="summary-tile-value">
            {formatNumber(generator.capacityKva)} kVA
          </strong>

          <span className="summary-tile-note">
            {[t(`generators.phases.${generator.phaseType}`), generator.controllerModel]
              .filter(Boolean)
              .join(" · ")}
          </span>
        </div>
      </div>

      <div className="view-tabs">
        <button
          className={activeTab === "fuel" ? "view-tab active" : "view-tab"}
          onClick={() => setActiveTab("fuel")}
        >
          {t("generators.tabFuel")}
        </button>

        <button
          className={activeTab === "readings" ? "view-tab active" : "view-tab"}
          onClick={() => setActiveTab("readings")}
        >
          {t("generators.tabReadings")}
        </button>
      </div>

      {loadError && <div className="subscribers-error">{loadError}</div>}

      {activeTab === "fuel" && (
        <>
          <div className="generator-tab-toolbar">
            {!loading && fuelLogs.length > 0 && (
              <div className="fuel-totals">
                <div>
                  <span>{t("generators.fuelEntries")}</span>
                  <strong>{fuelLogs.length}</strong>
                </div>

                <div>
                  <span>{t("generators.totalLiters")}</span>
                  <strong>{formatNumber(totalLiters)} L</strong>
                </div>

                {hasCost && (
                  <div>
                    <span>{t("generators.totalCost")}</span>
                    <strong>{formatNumber(totalCost)}</strong>
                  </div>
                )}
              </div>
            )}

            <button className="primary-button" onClick={() => setModal("fuel")}>
              {t("generators.addFuel")}
            </button>
          </div>

          <div className="subscribers-table-wrap">
            {loading ? (
              <div className="subscribers-empty">
                {t("generators.loadingLogs")}
              </div>
            ) : fuelLogs.length === 0 ? (
              <div className="subscribers-empty">
                {t("generators.noFuelYet")}
              </div>
            ) : (
              <table className="subscribers-table">
                <thead>
                  <tr>
                    <th>{t("generators.date")}</th>
                    <th>{t("generators.liters")}</th>
                    <th>{t("generators.cost")}</th>
                    <th>{t("subscribers.notes")}</th>
                    <th>{t("generators.recordedBy")}</th>
                  </tr>
                </thead>

                <tbody>
                  {fuelLogs.map((log) => (
                    <tr key={log.id}>
                      <td>{formatDate(log.date)}</td>
                      <td className="numeric-cell">
                        {formatNumber(log.litersAdded)} L
                      </td>
                      <td className="numeric-cell">{formatNumber(log.cost)}</td>
                      <td className="log-notes">{log.notes || "—"}</td>
                      <td>{log.recordedByName || "—"}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </div>
        </>
      )}

      {activeTab === "readings" && (
        <>
          <div className="generator-tab-toolbar">
            <button
              className="primary-button"
              onClick={() => setModal("reading")}
            >
              {t("generators.addReading")}
            </button>
          </div>

          <div className="subscribers-table-wrap">
            {loading ? (
              <div className="subscribers-empty">
                {t("generators.loadingLogs")}
              </div>
            ) : readings.length === 0 ? (
              <div className="subscribers-empty">
                {t("generators.noReadingsYet")}
              </div>
            ) : (
              <table className="subscribers-table">
                <thead>
                  <tr>
                    <th>{t("generators.date")}</th>
                    <th>{t("generators.runHours")}</th>
                    <th>{t("generators.oilStatus")}</th>
                    <th>{t("generators.temperature")}</th>
                    <th>{t("generators.recordedBy")}</th>
                  </tr>
                </thead>

                <tbody>
                  {readings.map((log) => (
                    <tr key={log.id}>
                      <td>{formatDate(log.date)}</td>
                      <td className="numeric-cell">
                        {formatNumber(log.runHours, 1)} h
                      </td>
                      <td>
                        <span className={`status-badge oil-${log.oilStatus}`}>
                          {t(`generators.oil.${log.oilStatus}`)}
                        </span>
                      </td>
                      <td className="numeric-cell">
                        {log.tempC == null ? "—" : `${formatNumber(log.tempC, 1)} °C`}
                      </td>
                      <td>{log.recordedByName || "—"}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </div>
        </>
      )}

      {modal === "fuel" && (
        <FuelModal
          onClose={() => setModal(null)}
          onSave={handleAddFuel}
          t={t}
        />
      )}

      {modal === "reading" && (
        <ReadingModal
          lastReading={readings[0]}
          onClose={() => setModal(null)}
          onSave={handleAddReading}
          t={t}
        />
      )}
    </>
  );
}

function GeneratorModal({ mode, generator, buildings, onClose, onSave, t }) {
  const [name, setName] = useState(generator?.name || "");

  const [buildingId, setBuildingId] = useState(
    generator?.buildingId ? String(generator.buildingId) : "",
  );

  const [brandModel, setBrandModel] = useState(generator?.brandModel || "");

  const [controllerModel, setControllerModel] = useState(
    generator?.controllerModel || "",
  );

  const [capacityKva, setCapacityKva] = useState(
    generator ? String(generator.capacityKva) : "",
  );

  const [totalAmps, setTotalAmps] = useState(
    generator ? String(generator.totalAmpsAvailable) : "",
  );

  const [pricePerAmp, setPricePerAmp] = useState(
    String(generator?.pricePerAmpMonthly ?? 0),
  );

  const [phaseType, setPhaseType] = useState(
    generator?.phaseType || PHASES[0],
  );

  const [status, setStatus] = useState(generator?.status || STATUSES[0]);

  const [saving, setSaving] = useState(false);

  const [formError, setFormError] = useState("");

  const buildingChoices =
    generator?.buildingId && !buildings.some((b) => b.id === generator.buildingId)
      ? [...buildings, { id: generator.buildingId, name: generator.buildingName }]
      : buildings;

  const handleSubmit = async (e) => {
    e.preventDefault();

    setFormError("");
    setSaving(true);

    try {
      await onSave({
        name,
        buildingId: buildingId === "" ? null : Number(buildingId),
        brandModel: brandModel || null,
        controllerModel: controllerModel || null,
        capacityKva: Number(capacityKva),
        totalAmpsAvailable: Number(totalAmps),
        pricePerAmpMonthly: Number(pricePerAmp),
        phaseType,
        status,
      });
    } catch (err) {
      console.error(err);

      setFormError(err.serverMessage || t("generators.saveError"));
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
            {mode === "edit"
              ? t("generators.editGenerator")
              : t("generators.addGeneratorTitle")}
          </h3>

          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit}>
          <div className="form-row">
            <div className="form-group">
              <label>{t("generators.name")}</label>

              <input
                type="text"
                value={name}
                onChange={(e) => setName(e.target.value)}
                placeholder={t("generators.namePlaceholder")}
                maxLength={100}
                required
              />
            </div>

            <div className="form-group">
              <label>{t("subscribers.building")}</label>

              <select
                value={buildingId}
                onChange={(e) => setBuildingId(e.target.value)}
              >
                <option value="">{t("subscribers.noBuilding")}</option>

                {buildingChoices.map((building) => (
                  <option key={building.id} value={building.id}>
                    {building.name}
                    {building.area ? ` — ${building.area}` : ""}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div className="form-row">
            <div className="form-group">
              <label>{t("generators.brandModel")}</label>

              <input
                type="text"
                value={brandModel}
                onChange={(e) => setBrandModel(e.target.value)}
                placeholder={t("generators.brandModelPlaceholder")}
                maxLength={100}
              />
            </div>

            <div className="form-group">
              <label>{t("generators.controllerModel")}</label>

              <input
                type="text"
                value={controllerModel}
                onChange={(e) => setControllerModel(e.target.value)}
                placeholder={t("generators.controllerModelPlaceholder")}
                maxLength={100}
              />
            </div>
          </div>

          <div className="form-row">
            <div className="form-group">
              <label>{t("generators.capacityKva")}</label>

              <input
                type="number"
                min="0.1"
                step="0.1"
                value={capacityKva}
                onChange={(e) => setCapacityKva(e.target.value)}
                required
              />
            </div>

            <div className="form-group">
              <label>{t("generators.phaseType")}</label>

              <select
                value={phaseType}
                onChange={(e) => setPhaseType(e.target.value)}
              >
                {PHASES.map((phase) => (
                  <option key={phase} value={phase}>
                    {t(`generators.phases.${phase}`)}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div className="form-row">
            <div className="form-group">
              <label>{t("generators.totalAmps")}</label>

              <input
                type="number"
                min="0.1"
                step="0.1"
                value={totalAmps}
                onChange={(e) => setTotalAmps(e.target.value)}
                required
              />

              {mode === "edit" && generator.ampsAllocated > 0 && (
                <p className="form-hint">
                  {t("generators.totalAmpsHint", {
                    amps: formatNumber(generator.ampsAllocated),
                  })}
                </p>
              )}
            </div>

            <div className="form-group">
              <label>{t("generators.pricePerAmp")}</label>

              <input
                type="number"
                min="0"
                step="0.01"
                value={pricePerAmp}
                onChange={(e) => setPricePerAmp(e.target.value)}
                required
              />
            </div>
          </div>

          <div className="form-group">
            <label>{t("generators.operationalStatus")}</label>

            <select value={status} onChange={(e) => setStatus(e.target.value)}>
              {STATUSES.map((option) => (
                <option key={option} value={option}>
                  {t(`generators.statuses.${option}`)}
                </option>
              ))}
            </select>
          </div>

          {formError && <div className="subscribers-error">{formError}</div>}

          <div className="modal-actions">
            <button
              type="button"
              className="secondary-button"
              onClick={onClose}
            >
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

function FuelModal({ onClose, onSave, t }) {
  const [date, setDate] = useState(todayInput());

  const [liters, setLiters] = useState("");

  const [cost, setCost] = useState("");

  const [notes, setNotes] = useState("");

  const [saving, setSaving] = useState(false);

  const [formError, setFormError] = useState("");

  const handleSubmit = async (e) => {
    e.preventDefault();

    setFormError("");
    setSaving(true);

    try {
      await onSave({
        date: dateInputToApi(date),
        litersAdded: Number(liters),
        cost: cost === "" ? null : Number(cost),
        notes: notes || null,
      });
    } catch (err) {
      console.error(err);

      setFormError(err.serverMessage || t("generators.saveFuelError"));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-box" onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h3>{t("generators.addFuelTitle")}</h3>

          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit}>
          <div className="form-group">
            <label>{t("generators.date")}</label>

            <input
              type="date"
              value={date}
              max={todayInput()}
              onChange={(e) => setDate(e.target.value)}
              required
            />
          </div>

          <div className="form-row">
            <div className="form-group">
              <label>{t("generators.litersAdded")}</label>

              <input
                type="number"
                min="0.01"
                step="0.01"
                value={liters}
                onChange={(e) => setLiters(e.target.value)}
                required
              />
            </div>

            <div className="form-group">
              <label>{t("generators.cost")}</label>

              <input
                type="number"
                min="0"
                step="0.01"
                value={cost}
                onChange={(e) => setCost(e.target.value)}
              />
            </div>
          </div>

          <div className="form-group">
            <label>{t("subscribers.notes")}</label>

            <textarea
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              maxLength={500}
              rows="3"
            />
          </div>

          {formError && <div className="subscribers-error">{formError}</div>}

          <div className="modal-actions">
            <button
              type="button"
              className="secondary-button"
              onClick={onClose}
            >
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

function ReadingModal({ lastReading, onClose, onSave, t }) {
  const [date, setDate] = useState(todayInput());

  const [runHours, setRunHours] = useState("");

  const [oilStatus, setOilStatus] = useState(OIL_STATUSES[0]);

  const [tempC, setTempC] = useState("");

  const [saving, setSaving] = useState(false);

  const [formError, setFormError] = useState("");

  const handleSubmit = async (e) => {
    e.preventDefault();

    setFormError("");
    setSaving(true);

    try {
      await onSave({
        date: dateInputToApi(date),
        runHours: Number(runHours),
        oilStatus,
        tempC: tempC === "" ? null : Number(tempC),
      });
    } catch (err) {
      console.error(err);

      setFormError(err.serverMessage || t("generators.saveReadingError"));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-box" onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h3>{t("generators.addReadingTitle")}</h3>

          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit}>
          <div className="form-group">
            <label>{t("generators.date")}</label>

            <input
              type="date"
              value={date}
              max={todayInput()}
              onChange={(e) => setDate(e.target.value)}
              required
            />
          </div>

          <div className="form-group">
            <label>{t("generators.runHours")}</label>

            <input
              type="number"
              min="0"
              step="0.1"
              value={runHours}
              onChange={(e) => setRunHours(e.target.value)}
              required
            />

            {lastReading && (
              <p className="form-hint">
                {t("generators.lastRunHours", {
                  hours: formatNumber(lastReading.runHours, 1),
                  date: formatDate(lastReading.date),
                })}
              </p>
            )}
          </div>

          <div className="form-row">
            <div className="form-group">
              <label>{t("generators.oilStatus")}</label>

              <select
                value={oilStatus}
                onChange={(e) => setOilStatus(e.target.value)}
              >
                {OIL_STATUSES.map((option) => (
                  <option key={option} value={option}>
                    {t(`generators.oil.${option}`)}
                  </option>
                ))}
              </select>
            </div>

            <div className="form-group">
              <label>{t("generators.temperature")}</label>

              <input
                type="number"
                min="-50"
                max="200"
                step="0.1"
                value={tempC}
                onChange={(e) => setTempC(e.target.value)}
              />
            </div>
          </div>

          {formError && <div className="subscribers-error">{formError}</div>}

          <div className="modal-actions">
            <button
              type="button"
              className="secondary-button"
              onClick={onClose}
            >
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

export default Generators;
