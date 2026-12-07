import { useEffect, useState } from "react";
import { useLocation } from "react-router-dom";
import {
  getSubscribers,
  createSubscriber,
  updateSubscriber,
  deleteSubscriber,
  toggleSubscriberStatus,
  getBuildings,
  getBuildingOptions,
  createBuilding,
  updateBuilding,
  deleteBuilding,
  toggleBuildingStatus,
} from "../services/subscribers/api";
import { getUsers } from "../services/users/api";
import { getGeneratorOptions } from "../services/generators/api";

import Navbar from "../components/Navbar";
import ConfirmDialog from "../components/ConfirmDialog";
import { useLanguage } from "../context/useLanguage";
import { isAdmin as isAdminRole } from "../services/apiClient";
import "../styles/subscribers.css";

function formatAmps(value) {
  return Number(value).toLocaleString(undefined, { maximumFractionDigits: 2 });
}

function Subscribers() {
  const { t } = useLanguage();
  const location = useLocation();
  const isAdmin = isAdminRole();

  const [subscribers, setSubscribers] = useState([]);
  const [buildings, setBuildings] = useState([]);
  const [buildingOptions, setBuildingOptions] = useState([]);
  const [generatorOptions, setGeneratorOptions] = useState([]);
  const [owners, setOwners] = useState([]);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const [activeView, setActiveView] = useState("subscribers");

  const [search, setSearch] = useState("");
  const [buildingFilter, setBuildingFilter] = useState("");
  const [ownerFilter, setOwnerFilter] = useState(
    location.state?.ownerId ? String(location.state.ownerId) : "",
  );

  const [modalMode, setModalMode] = useState(null);
  const [activeSubscriber, setActiveSubscriber] = useState(null);
  const [activeBuilding, setActiveBuilding] = useState(null);
  const [createdSubscriber, setCreatedSubscriber] = useState(null);

  const [deleteTarget, setDeleteTarget] = useState(null);
  const [deleteType, setDeleteType] = useState(null);

  useEffect(() => {
    let cancelled = false;

    const loadData = async () => {
      try {
        const [subscriberData, buildingData, optionData, generatorData, userData] =
          await Promise.all([
            getSubscribers(),
            getBuildings(),
            getBuildingOptions(),
            getGeneratorOptions(),
            isAdmin ? getUsers() : Promise.resolve([]),
          ]);

        if (cancelled) return;

        setSubscribers(subscriberData);
        setBuildings(buildingData);
        setBuildingOptions(optionData);
        setGeneratorOptions(generatorData);
        setOwners(userData.filter((u) => u.roleName === "GeneratorOwner"));
      } catch (err) {
        console.error("Failed to load data:", err);
        if (!cancelled) setError(t("subscribers.loadError"));
      } finally {
        if (!cancelled) setLoading(false);
      }
    };

    loadData();

    return () => {
      cancelled = true;
    };
  }, [isAdmin, t]);

  const refreshLookups = async () => {
    try {
      const [buildingData, optionData, generatorData] = await Promise.all([
        getBuildings(),
        getBuildingOptions(),
        getGeneratorOptions(),
      ]);

      setBuildings(buildingData);
      setBuildingOptions(optionData);
      setGeneratorOptions(generatorData);
    } catch (err) {
      console.error("Failed to refresh buildings and generators:", err);
    }
  };

  const openAddSubscriberModal = () => {
    setActiveSubscriber(null);
    setModalMode("addSubscriber");
  };

  const openEditSubscriberModal = (subscriber) => {
    setActiveSubscriber(subscriber);
    setModalMode("editSubscriber");
  };

  const handleSubscriberSave = async (formData) => {
    try {
      if (modalMode === "editSubscriber") {
        const updated = await updateSubscriber(activeSubscriber.id, formData);
        setSubscribers((prev) =>
          prev.map((s) => (s.id === updated.id ? updated : s)),
        );
      } else {
        const created = await createSubscriber(formData);
        setSubscribers((prev) => [created, ...prev]);
        setCreatedSubscriber(created);
      }
      closeModal();
      refreshLookups();
    } catch (err) {
      console.error("Failed to save subscriber:", err);
      throw err;
    }
  };

  const handleToggleSubscriberStatus = async (subscriber) => {
    const nextStatus = !subscriber.isActive;

    setSubscribers((prev) =>
      prev.map((s) =>
        s.id === subscriber.id
          ? {
              ...s,
              isActive: nextStatus,
            }
          : s,
      ),
    );

    try {
      const updated = await toggleSubscriberStatus(subscriber.id, nextStatus);

      setSubscribers((prev) =>
        prev.map((s) => (s.id === updated.id ? updated : s)),
      );

      refreshLookups();
    } catch (err) {
      console.error("Failed to update subscriber status:", err);

      setSubscribers((prev) =>
        prev.map((s) =>
          s.id === subscriber.id
            ? {
                ...s,
                isActive: subscriber.isActive,
              }
            : s,
        ),
      );

      setError(err.serverMessage || t("subscribers.subscriberStatusError"));
    }
  };

  const openAddBuildingModal = () => {
    setActiveBuilding(null);
    setModalMode("addBuilding");
  };

  const openEditBuildingModal = (building) => {
    setActiveBuilding(building);
    setModalMode("editBuilding");
  };

  const handleBuildingSave = async (formData) => {
    try {
      if (modalMode === "editBuilding") {
        const updated = await updateBuilding(activeBuilding.id, formData);

        setBuildings((prev) =>
          prev.map((b) => (b.id === updated.id ? updated : b)),
        );
      } else {
        const created = await createBuilding(formData);

        setBuildings((prev) =>
          [...prev, created].sort((a, b) => a.name.localeCompare(b.name)),
        );
      }

      closeModal();
      refreshLookups();
    } catch (err) {
      console.error("Failed to save building:", err);

      throw err;
    }
  };

  const handleToggleBuildingStatus = async (building) => {
    const nextStatus = !building.isActive;

    setBuildings((prev) =>
      prev.map((b) =>
        b.id === building.id
          ? {
              ...b,
              isActive: nextStatus,
            }
          : b,
      ),
    );

    try {
      const updated = await toggleBuildingStatus(building.id, nextStatus);

      setBuildings((prev) =>
        prev.map((b) => (b.id === updated.id ? updated : b)),
      );

      refreshLookups();
    } catch (err) {
      console.error("Failed to update building status:", err);

      setBuildings((prev) =>
        prev.map((b) =>
          b.id === building.id
            ? {
                ...b,
                isActive: building.isActive,
              }
            : b,
        ),
      );

      setError(t("subscribers.buildingStatusError"));
    }
  };

  const askDeleteSubscriber = (subscriber) => {
    setDeleteTarget(subscriber);
    setDeleteType("subscriber");
  };

  const askDeleteBuilding = (building) => {
    setDeleteTarget(building);
    setDeleteType("building");
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;

    try {
      if (deleteType === "subscriber") {
        await deleteSubscriber(deleteTarget.id);

        setSubscribers((prev) => prev.filter((s) => s.id !== deleteTarget.id));
      }

      if (deleteType === "building") {
        await deleteBuilding(deleteTarget.id);

        setBuildings((prev) => prev.filter((b) => b.id !== deleteTarget.id));

        setSubscribers((prev) =>
          prev.map((s) =>
            s.buildingId === deleteTarget.id
              ? {
                  ...s,
                  buildingId: null,
                  buildingName: null,
                }
              : s,
          ),
        );
      }

      refreshLookups();

      setDeleteTarget(null);
      setDeleteType(null);
    } catch (err) {
      console.error("Failed to delete:", err);

      setError(
        err.serverMessage ||
          (deleteType === "building"
            ? t("subscribers.deleteBuildingError")
            : t("subscribers.deleteSubscriberError")),
      );

      setDeleteTarget(null);
      setDeleteType(null);
    }
  };

  const closeModal = () => {
    setModalMode(null);
    setActiveSubscriber(null);
    setActiveBuilding(null);
  };

  const filteredSubscribers = subscribers.filter((s) => {
    const q = search.trim().toLowerCase();

    const matchesSearch =
      !q ||
      s.fullName?.toLowerCase().includes(q) ||
      s.email?.toLowerCase().includes(q) ||
      s.phone?.toLowerCase().includes(q) ||
      s.address?.toLowerCase().includes(q);

    const matchesBuilding =
      !buildingFilter ||
      (buildingFilter === "none"
        ? !s.buildingId
        : String(s.buildingId) === String(buildingFilter));

    const matchesOwner =
      !isAdmin || !ownerFilter || String(s.ownerId) === String(ownerFilter);

    return matchesSearch && matchesBuilding && matchesOwner;
  });

  const visibleBuildings = isAdmin
    ? buildings
    : buildings.filter((b) => b.subscriberCount > 0);

  return (
    <div className="subscribers-layout">
      <Navbar />

      <main className="subscribers-page">
        <div className="subscribers-header">
          <div>
            <h2>{t("subscribers.title")}</h2>

            <p>{t("subscribers.subtitle")}</p>
          </div>

          {activeView === "subscribers" ? (
            <button className="primary-button" onClick={openAddSubscriberModal}>
              {t("subscribers.addSubscriber")}
            </button>
          ) : (
            <button className="primary-button" onClick={openAddBuildingModal}>
              {t("subscribers.addBuilding")}
            </button>
          )}
        </div>

        <div className="view-tabs">
          <button
            className={
              activeView === "subscribers" ? "view-tab active" : "view-tab"
            }
            onClick={() => setActiveView("subscribers")}
          >
            {t("subscribers.tabSubscribers")}
          </button>

          <button
            className={
              activeView === "buildings" ? "view-tab active" : "view-tab"
            }
            onClick={() => setActiveView("buildings")}
          >
            {t("subscribers.tabBuildings")}
          </button>
        </div>

        {activeView === "subscribers" && (
          <>
            <div className="subscribers-toolbar">
              <input
                type="text"
                className="subscribers-search"
                placeholder={t("subscribers.searchPlaceholder")}
                value={search}
                onChange={(e) => setSearch(e.target.value)}
              />

              <select
                className="building-filter"
                value={buildingFilter}
                onChange={(e) => setBuildingFilter(e.target.value)}
              >
                <option value="">{t("subscribers.allBuildings")}</option>

                <option value="none">{t("subscribers.noBuilding")}</option>

                {visibleBuildings.map((building) => (
                  <option key={building.id} value={building.id}>
                    {building.name}
                  </option>
                ))}
              </select>

              {isAdmin && (
                <select
                  className="building-filter"
                  value={ownerFilter}
                  onChange={(e) => setOwnerFilter(e.target.value)}
                >
                  <option value="">{t("subscribers.allOwners")}</option>

                  {owners.map((owner) => (
                    <option key={owner.id} value={owner.id}>
                      {owner.fullName}
                    </option>
                  ))}
                </select>
              )}
            </div>

            {error && <div className="subscribers-error">{error}</div>}

            <div className="subscribers-table-wrap">
              {loading ? (
                <div className="subscribers-empty">
                  {t("subscribers.loadingSubscribers")}
                </div>
              ) : filteredSubscribers.length === 0 ? (
                <div className="subscribers-empty">
                  {search || buildingFilter || ownerFilter
                    ? t("subscribers.noneMatchFilters")
                    : t("subscribers.noSubscribersYet")}
                </div>
              ) : (
                <table className="subscribers-table">
                  <thead>
                    <tr>
                      <th>{t("common.name")}</th>
                      <th>{t("subscribers.building")}</th>
                      <th>{t("subscribers.generator")}</th>
                      {isAdmin && <th>{t("subscribers.owner")}</th>}
                      <th>{t("common.email")}</th>
                      <th>{t("common.phone")}</th>
                      <th>{t("common.address")}</th>
                      <th>{t("common.status")}</th>
                      <th className="actions-col">{t("common.actions")}</th>
                    </tr>
                  </thead>

                  <tbody>
                    {filteredSubscribers.map((s) => (
                      <tr key={s.id}>
                        <td>
                          <div className="subscriber-name">
                            <div className="subscriber-avatar">
                              {s.fullName?.charAt(0)?.toUpperCase() || "?"}
                            </div>

                            <span>{s.fullName}</span>
                          </div>
                        </td>

                        <td>
                          {s.buildingName ? (
                            <span className="building-name">
                              🏢 {s.buildingName}
                            </span>
                          ) : (
                            <span className="no-building">
                              {t("subscribers.noBuilding")}
                            </span>
                          )}
                        </td>

                        <td>
                          {s.generatorName ? (
                            <span className="building-name">
                              ⚡ {s.generatorName} · {formatAmps(s.ampereAllocation)} A
                            </span>
                          ) : (
                            <span className="no-building">
                              {t("subscribers.noGenerator")}
                            </span>
                          )}
                        </td>

                        {isAdmin && <td>{s.ownerName || "—"}</td>}

                        <td>{s.email}</td>

                        <td>{s.phone || "—"}</td>

                        <td>{s.address || "—"}</td>

                        <td>
                          <span
                            className={`status-badge ${
                              s.isActive ? "status-active" : "status-inactive"
                            }`}
                          >
                            {s.isActive
                              ? t("common.active")
                              : t("common.inactive")}
                          </span>
                        </td>

                        <td className="actions-col">
                          <div className="row-actions">
                            <button
                              className="icon-action"
                              title={t("common.edit")}
                              onClick={() => openEditSubscriberModal(s)}
                            >
                              ✎
                            </button>

                            <button
                              className="icon-action"
                              title={
                                s.isActive
                                  ? t("common.deactivate")
                                  : t("common.activate")
                              }
                              onClick={() => handleToggleSubscriberStatus(s)}
                            >
                              ⏻
                            </button>

                            <button
                              className="icon-action icon-action-danger"
                              title={t("common.delete")}
                              onClick={() => askDeleteSubscriber(s)}
                            >
                              ✕
                            </button>
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
            </div>
          </>
        )}

        {activeView === "buildings" && (
          <>
            {error && <div className="subscribers-error">{error}</div>}

            {loading ? (
              <div className="subscribers-empty">
                {t("subscribers.loadingBuildings")}
              </div>
            ) : visibleBuildings.length === 0 ? (
              <div className="buildings-empty">
                <div className="empty-building-icon">🏢</div>

                <h3>{t("subscribers.noBuildingsYet")}</h3>

                <p>{t("subscribers.noBuildingsHint")}</p>

                <button
                  className="primary-button"
                  onClick={openAddBuildingModal}
                >
                  {t("subscribers.addBuilding")}
                </button>
              </div>
            ) : (
              <div className="buildings-grid">
                {visibleBuildings.map((building) => (
                  <div className="building-card" key={building.id}>
                    <div className="building-card-header">
                      <div className="building-icon">🏢</div>

                      <span
                        className={`status-badge ${
                          building.isActive
                            ? "status-active"
                            : "status-inactive"
                        }`}
                      >
                        {building.isActive
                          ? t("common.active")
                          : t("common.inactive")}
                      </span>
                    </div>

                    <h3>{building.name}</h3>

                    <p className="building-address">
                      {building.address ||
                        building.area ||
                        t("subscribers.noAddressProvided")}
                    </p>

                    <div className="building-stats">
                      <div>
                        <strong>{building.subscriberCount}</strong>

                        <span>{t("subscribers.tabSubscribers")}</span>
                      </div>

                      <div>
                        <strong>{building.activeSubscriberCount}</strong>

                        <span>{t("common.active")}</span>
                      </div>
                    </div>

                    <div className="building-card-actions">
                      <button
                        className="secondary-button"
                        onClick={() => {
                          setBuildingFilter(building.id);
                          setActiveView("subscribers");
                        }}
                      >
                        {t("subscribers.viewSubscribers")}
                      </button>

                      {isAdmin && (
                        <>
                          <button
                            className="icon-action"
                            title={t("common.edit")}
                            onClick={() => openEditBuildingModal(building)}
                          >
                            ✎
                          </button>

                          <button
                            className="icon-action"
                            title={
                              building.isActive
                                ? t("common.deactivate")
                                : t("common.activate")
                            }
                            onClick={() => handleToggleBuildingStatus(building)}
                          >
                            ⏻
                          </button>

                          <button
                            className="icon-action icon-action-danger"
                            title={t("common.delete")}
                            onClick={() => askDeleteBuilding(building)}
                          >
                            ✕
                          </button>
                        </>
                      )}
                    </div>
                  </div>
                ))}
              </div>
            )}
          </>
        )}

        {(modalMode === "addSubscriber" || modalMode === "editSubscriber") && (
          <SubscriberModal
            mode={modalMode === "editSubscriber" ? "edit" : "add"}
            subscriber={activeSubscriber}
            buildings={buildingOptions}
            generators={generatorOptions}
            owners={owners}
            isAdmin={isAdmin}
            onClose={closeModal}
            onSave={handleSubscriberSave}
            t={t}
          />
        )}

        {createdSubscriber?.activationCode && (
          <div className="activation-code-banner">
            {t("subscribers.sendCodeTo")} {createdSubscriber.phoneNumber}:{" "}
            <strong>{createdSubscriber.activationCode}</strong>
            <button
              className="modal-close"
              onClick={() => setCreatedSubscriber(null)}
            >
              ✕
            </button>
          </div>
        )}

        {(modalMode === "addBuilding" || modalMode === "editBuilding") && (
          <BuildingModal
            mode={modalMode === "editBuilding" ? "edit" : "add"}
            building={activeBuilding}
            onClose={closeModal}
            onSave={handleBuildingSave}
            t={t}
          />
        )}

        {deleteTarget && (
          <ConfirmDialog
            title={
              deleteType === "building"
                ? t("subscribers.deleteBuildingTitle")
                : t("subscribers.deleteSubscriberTitle")
            }
            message={
              deleteType === "building"
                ? t("subscribers.deleteBuildingMessage", {
                    name: deleteTarget.name,
                  })
                : t("subscribers.deleteSubscriberMessage", {
                    name: deleteTarget.fullName,
                  })
            }
            confirmLabel={t("common.delete")}
            onConfirm={handleDelete}
            onCancel={() => {
              setDeleteTarget(null);
              setDeleteType(null);
            }}
            t={t}
          />
        )}
      </main>
    </div>
  );
}

function SubscriberModal({
  mode,
  subscriber,
  buildings,
  generators,
  owners,
  isAdmin,
  onClose,
  onSave,
  t,
}) {
  const [fullName, setFullName] = useState(subscriber?.fullName || "");

  const [email, setEmail] = useState(subscriber?.email || "");

  const [phone, setPhone] = useState(subscriber?.phone || "");

  const [address, setAddress] = useState(subscriber?.address || "");

  const [buildingId, setBuildingId] = useState(
    subscriber?.buildingId ? String(subscriber.buildingId) : "",
  );

  const [ownerId, setOwnerId] = useState(
    subscriber?.ownerId ? String(subscriber.ownerId) : "",
  );

  const [generatorId, setGeneratorId] = useState(
    subscriber?.generatorId ? String(subscriber.generatorId) : "",
  );

  const [ampereAllocation, setAmpereAllocation] = useState(
    subscriber?.generatorId ? String(subscriber.ampereAllocation) : "",
  );

  const [saving, setSaving] = useState(false);

  const [formError, setFormError] = useState("");

  const showOwnerField = isAdmin && mode === "add";

  const generatorOwnerId = showOwnerField
    ? ownerId
    : String(subscriber?.ownerId ?? "");

  const generatorChoices = isAdmin
    ? generators.filter((g) => String(g.ownerId) === generatorOwnerId)
    : generators;

  const currentGeneratorMissing =
    subscriber?.generatorId &&
    !generatorChoices.some((g) => g.id === subscriber.generatorId);

  const selectedGenerator =
    generatorChoices.find((g) => String(g.id) === generatorId) ??
    (currentGeneratorMissing && String(subscriber.generatorId) === generatorId
      ? { id: subscriber.generatorId, name: subscriber.generatorName, ampsRemaining: null }
      : null);

  const ampsAvailable =
    selectedGenerator && selectedGenerator.ampsRemaining != null
      ? selectedGenerator.ampsRemaining +
        (subscriber?.isActive && subscriber.generatorId === selectedGenerator.id
          ? subscriber.ampereAllocation
          : 0)
      : null;

  const exceedsAvailable =
    ampsAvailable != null &&
    ampereAllocation !== "" &&
    Number(ampereAllocation) > ampsAvailable;

  const handleSubmit = async (e) => {
    e.preventDefault();

    setFormError("");
    setSaving(true);

    try {
      await onSave({
        fullName,
        email,
        phone,
        address,
        buildingId: buildingId === "" ? null : Number(buildingId),
        generatorId: generatorId === "" ? null : Number(generatorId),
        ampereAllocation: generatorId === "" ? 0 : Number(ampereAllocation),
        ...(showOwnerField ? { ownerId: Number(ownerId) } : {}),
      });
    } catch (err) {
      console.error(err);

      setFormError(err.serverMessage || t("subscribers.saveSubscriberError"));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div
        className="modal-box subscriber-modal"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="modal-header">
          <h3>
            {mode === "edit"
              ? t("subscribers.editSubscriber")
              : t("subscribers.addSubscriberTitle")}
          </h3>

          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit}>
          <div className="form-row">
            <div className="form-group">
              <label>{t("common.fullName")}</label>

              <input
                type="text"
                value={fullName}
                onChange={(e) => setFullName(e.target.value)}
                required
              />
            </div>

            <div className="form-group">
              <label>{t("common.phoneNumber")}</label>

              <input
                type="tel"
                value={phone}
                onChange={(e) => setPhone(e.target.value)}
                required
              />
            </div>
          </div>

          <div className="form-row">
            <div className="form-group">
              <label>{t("common.emailAddress")}</label>

              <input
                type="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                required
              />
            </div>

            <div className="form-group">
              <label>{t("common.address")}</label>

              <input
                type="text"
                value={address}
                onChange={(e) => setAddress(e.target.value)}
              />
            </div>
          </div>

          {showOwnerField && (
            <div className="form-group">
              <label>{t("subscribers.owner")}</label>

              <select
                value={ownerId}
                onChange={(e) => {
                  setOwnerId(e.target.value);
                  setGeneratorId("");
                  setAmpereAllocation("");
                }}
                required
              >
                <option value="" disabled>
                  {t("subscribers.selectOwner")}
                </option>

                {owners.map((owner) => (
                  <option key={owner.id} value={owner.id}>
                    {owner.fullName}
                  </option>
                ))}
              </select>
            </div>
          )}

          <div className="form-row">
            <div className="form-group">
              <label>{t("subscribers.building")}</label>

              <select
                value={buildingId}
                onChange={(e) => setBuildingId(e.target.value)}
              >
                <option value="">{t("subscribers.noBuilding")}</option>

                {buildings.map((building) => (
                  <option key={building.id} value={building.id}>
                    {building.name}
                    {building.area ? ` — ${building.area}` : ""}
                  </option>
                ))}
              </select>
            </div>

            <div className="form-group">
              <label>{t("subscribers.generator")}</label>

              <select
                value={generatorId}
                onChange={(e) => {
                  setGeneratorId(e.target.value);

                  if (e.target.value === "") {
                    setAmpereAllocation("");
                  }
                }}
              >
                <option value="">{t("subscribers.noGenerator")}</option>

                {generatorChoices.map((generator) => (
                  <option key={generator.id} value={generator.id}>
                    {generator.name} —{" "}
                    {t("subscribers.ampsFree", {
                      amps: formatAmps(generator.ampsRemaining),
                    })}
                  </option>
                ))}

                {currentGeneratorMissing && (
                  <option value={subscriber.generatorId}>
                    {subscriber.generatorName}
                  </option>
                )}
              </select>
            </div>
          </div>

          {generatorId !== "" && (
            <div className="form-row">
              <div />

              <div className="form-group">
                <label>{t("subscribers.amps")}</label>

                <input
                  type="number"
                  min="0.01"
                  step="0.01"
                  value={ampereAllocation}
                  onChange={(e) => setAmpereAllocation(e.target.value)}
                  required
                />

                {selectedGenerator && ampsAvailable != null && (
                  <p
                    className={
                      exceedsAvailable ? "form-hint form-warning" : "form-hint"
                    }
                  >
                    {t(
                      exceedsAvailable
                        ? "subscribers.ampsOverWarning"
                        : "subscribers.ampsAvailable",
                      {
                        amps: formatAmps(ampsAvailable),
                        name: selectedGenerator.name,
                      },
                    )}
                  </p>
                )}

                {selectedGenerator && ampsAvailable == null && (
                  <p className="form-hint">
                    {t("subscribers.ampsUnknown", {
                      name: selectedGenerator.name,
                    })}
                  </p>
                )}
              </div>
            </div>
          )}

          {formError &&<div className="subscribers-error">{formError}</div>}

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

function BuildingModal({ mode, building, onClose, onSave, t }) {
  const [name, setName] = useState(building?.name || "");

  const [address, setAddress] = useState(building?.address || "");

  const [area, setArea] = useState(building?.area || "");

  const [notes, setNotes] = useState(building?.notes || "");

  const [saving, setSaving] = useState(false);

  const [formError, setFormError] = useState("");

  const handleSubmit = async (e) => {
    e.preventDefault();

    setFormError("");
    setSaving(true);

    try {
      await onSave({
        name,
        address,
        area,
        notes,
      });
    } catch (err) {
      console.error(err);

      setFormError(t("subscribers.saveBuildingError"));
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
              ? t("subscribers.editBuilding")
              : t("subscribers.addBuildingTitle")}
          </h3>

          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit}>
          <div className="form-group">
            <label>{t("subscribers.buildingName")}</label>

            <input
              type="text"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder={t("subscribers.buildingNamePlaceholder")}
              required
            />
          </div>

          <div className="form-group">
            <label>{t("common.address")}</label>

            <input
              type="text"
              value={address}
              onChange={(e) => setAddress(e.target.value)}
              placeholder={t("subscribers.buildingAddressPlaceholder")}
            />
          </div>

          <div className="form-group">
            <label>{t("subscribers.area")}</label>

            <input
              type="text"
              value={area}
              onChange={(e) => setArea(e.target.value)}
              placeholder={t("subscribers.areaPlaceholder")}
            />
          </div>

          <div className="form-group">
            <label>{t("subscribers.notes")}</label>

            <textarea
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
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

export default Subscribers;
