import { useEffect, useState } from "react";
import "../styles/dashboard.css";
import Navbar from "../components/Navbar";
import ConfirmDialog from "../components/ConfirmDialog";
import "../styles/users.css";
import { useLanguage } from "../context/useLanguage";
import {
  getUsers,
  getRoles,
  createUser,
  updateUser,
  deleteUser,
  toggleUserStatus,
  resetUserPassword,
} from "../services/users/api";

function Users() {
  const { t } = useLanguage();
  const [users, setUsers] = useState([]);
  const [roles, setRoles] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [search, setSearch] = useState("");

  const [modalMode, setModalMode] = useState(null);
  const [activeUser, setActiveUser] = useState(null);
  const [deleteTarget, setDeleteTarget] = useState(null);
  const [resetTarget, setResetTarget] = useState(null);
  const [resetResult, setResetResult] = useState(null);

  // You change your own password in Settings, so the action is hidden on your own row.
  const currentEmail = localStorage.getItem("email");

  useEffect(() => {
    let cancelled = false;

    const loadData = async () => {
      try {
        const [usersData, rolesData] = await Promise.all([
          getUsers(),
          getRoles(),
        ]);

        if (cancelled) return;

        setUsers(usersData);
        setRoles(rolesData);
      } catch (err) {
        console.error("Failed to load users:", err);
        if (!cancelled) setError(t("users.loadError"));
      } finally {
        if (!cancelled) setLoading(false);
      }
    };

    loadData();

    return () => {
      cancelled = true;
    };
  }, [t]);

  const openAddModal = () => {
    setActiveUser(null);
    setModalMode("add");
  };

  const openEditModal = (user) => {
    setActiveUser(user);
    setModalMode("edit");
  };

  const closeModal = () => {
    setModalMode(null);
    setActiveUser(null);
  };

  const handleSave = async (formData) => {
    if (modalMode === "edit") {
      const updated = await updateUser(activeUser.id, formData);
      setUsers((prev) => prev.map((u) => (u.id === updated.id ? updated : u)));
    } else {
      const created = await createUser(formData);
      setUsers((prev) => [created, ...prev]);
    }
    closeModal();
  };

  const handleToggleStatus = async (user) => {
    const nextStatus = !user.isActive;

    setUsers((prev) =>
      prev.map((u) => (u.id === user.id ? { ...u, isActive: nextStatus } : u)),
    );

    try {
      await toggleUserStatus(user.id, nextStatus);
    } catch (err) {
      console.error("Failed to update status:", err);
      setUsers((prev) =>
        prev.map((u) =>
          u.id === user.id ? { ...u, isActive: user.isActive } : u,
        ),
      );
      setError(err.message || t("users.statusUpdateError"));
    }
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;

    try {
      await deleteUser(deleteTarget.id);
      setUsers((prev) => prev.filter((u) => u.id !== deleteTarget.id));
      setDeleteTarget(null);
    } catch (err) {
      console.error("Failed to delete user:", err);
      setError(err.message || "Couldn't delete user.");
      setDeleteTarget(null);
    }
  };

  const handleResetPassword = async () => {
    if (!resetTarget) return;

    try {
      setResetResult(await resetUserPassword(resetTarget.id));
    } catch (err) {
      console.error("Failed to reset password:", err);
      setError(err.serverMessage || t("users.resetPasswordError"));
    } finally {
      setResetTarget(null);
    }
  };

  const filteredUsers = users.filter((u) => {
    const q = search.trim().toLowerCase();
    if (!q) return true;
    return (
      u.fullName?.toLowerCase().includes(q) ||
      u.email?.toLowerCase().includes(q) ||
      u.roleName?.toLowerCase().includes(q)
    );
  });

  return (
    <div className="users-layout">
      <Navbar />

      <main className="users-page">
          <div className="users-header">
            <div>
              <h2>{t("users.title")}</h2>
              <p>{t("users.subtitle")}</p>
            </div>

            <button className="primary-button" onClick={openAddModal}>
              {t("users.addUser")}
            </button>
          </div>

          <div className="users-toolbar">
            <input
              type="text"
              className="users-search"
              placeholder={t("users.searchPlaceholder")}
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
          </div>

          {error && <div className="users-error">{error}</div>}

          <div className="users-table-wrap">
            {loading ? (
              <div className="users-empty">{t("users.loading")}</div>
            ) : filteredUsers.length === 0 ? (
              <div className="users-empty">
                {search ? t("users.noneMatch") : t("users.noneYet")}
              </div>
            ) : (
              <table className="users-table">
                <thead>
                  <tr>
                    <th>{t("common.name")}</th>
                    <th>{t("common.email")}</th>
                    <th>{t("common.role")}</th>
                    <th>{t("common.status")}</th>
                    <th className="actions-col">{t("common.actions")}</th>
                  </tr>
                </thead>
                <tbody>
                  {filteredUsers.map((u) => (
                    <tr key={u.id}>
                      <td>
                        <div className="user-name">
                          <div className="user-avatar">
                            {u.fullName?.charAt(0)?.toUpperCase() || "?"}
                          </div>
                          <span>{u.fullName}</span>
                        </div>
                      </td>
                      <td>{u.email}</td>
                      <td>
                        <span className="role-badge">{u.roleName}</span>
                      </td>
                      <td>
                        <span
                          className={`status-badge ${
                            u.isActive ? "status-active" : "status-inactive"
                          }`}
                        >
                          {u.isActive ? t("common.active") : t("common.inactive")}
                        </span>
                      </td>
                      <td className="actions-col">
                        <div className="row-actions">
                          {u.email !== currentEmail && (
                            <button
                              type="button"
                              className="secondary-button small reset-password-button"
                              onClick={() => setResetTarget(u)}
                            >
                              {t("users.resetPassword")}
                            </button>
                          )}
                          <button
                            className="icon-action"
                            title={t("common.edit")}
                            onClick={() => openEditModal(u)}
                          >
                            ✎
                          </button>
                          <button
                            className="icon-action"
                            title={u.isActive ? t("common.deactivate") : t("common.activate")}
                            onClick={() => handleToggleStatus(u)}
                          >
                            ⏻
                          </button>
                          <button
                            className="icon-action icon-action-danger"
                            title={t("common.delete")}
                            onClick={() => setDeleteTarget(u)}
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

          {modalMode && (
            <UserModal
              mode={modalMode}
              user={activeUser}
              roles={roles}
              onClose={closeModal}
              onSave={handleSave}
              onResetPassword={
                modalMode === "edit" && activeUser?.email !== currentEmail
                  ? () => {
                      closeModal();
                      setResetTarget(activeUser);
                    }
                  : null
              }
              t={t}
            />
          )}

          {resetTarget && (
            <ConfirmDialog
              title={t("users.resetPasswordTitle")}
              message={t("users.resetPasswordMessage", {
                name: resetTarget.fullName,
              })}
              confirmLabel={t("users.resetPassword")}
              onConfirm={handleResetPassword}
              onCancel={() => setResetTarget(null)}
              t={t}
            />
          )}

          {resetResult && (
            <TemporaryPasswordDialog
              result={resetResult}
              onClose={() => setResetResult(null)}
              t={t}
            />
          )}

          {deleteTarget && (
            <ConfirmDialog
              title={t("users.deleteTitle")}
              message={t("users.deleteMessage", { name: deleteTarget.fullName })}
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

function UserModal({ mode, user, roles, onClose, onSave, onResetPassword, t }) {
  const [fullName, setFullName] = useState(user?.fullName || "");
  const [email, setEmail] = useState(user?.email || "");
  const [password, setPassword] = useState("");
  const [roleId, setRoleId] = useState(user?.roleId || roles[0]?.id || "");
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState("");

  const handleSubmit = async (e) => {
    e.preventDefault();
    setFormError("");
    setSaving(true);

    try {
      const payload =
        mode === "edit"
          ? { fullName, email, roleId: Number(roleId) }
          : { fullName, email, password, roleId: Number(roleId) };

      await onSave(payload);
    } catch (err) {
      setFormError(err.message || "Couldn't save user. Please try again.");
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-box" onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h3>{mode === "edit" ? t("users.editUser") : t("users.addUserTitle")}</h3>
          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit}>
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
            <label>{t("common.emailAddress")}</label>
            <input
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              required
            />
          </div>

          {mode === "add" && (
            <div className="form-group">
              <label>{t("users.initialPassword")}</label>
              <input
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                minLength={8}
                maxLength={72}
                required
              />
            </div>
          )}

          <div className="form-group">
            <label>{t("common.role")}</label>
            <select
              value={roleId}
              onChange={(e) => setRoleId(e.target.value)}
              required
            >
              {roles.map((r) => (
                <option key={r.id} value={r.id}>
                  {r.name}
                </option>
              ))}
            </select>
          </div>

          {formError && <div className="users-error">{formError}</div>}

          <div className="modal-actions modal-actions-split">
            {onResetPassword && (
              <button
                type="button"
                className="secondary-button"
                onClick={onResetPassword}
              >
                {t("users.resetPassword")}
              </button>
            )}

            <div className="modal-actions-end">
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
          </div>
        </form>
      </div>
    </div>
  );
}

// The temporary password is shown once, here, and never again - it is only stored hashed.
function TemporaryPasswordDialog({ result, onClose, t }) {
  const [copied, setCopied] = useState(false);

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(result.temporaryPassword);
      setCopied(true);
    } catch (err) {
      console.error("Couldn't copy the password:", err);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div
        className="modal-box modal-box-sm"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="modal-header">
          <h3>{t("users.temporaryPasswordTitle")}</h3>

          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        <p className="modal-message">
          {t("users.temporaryPasswordMessage", { name: result.fullName })}
        </p>

        <div className="temporary-password">
          <code>{result.temporaryPassword}</code>

          <button type="button" className="secondary-button" onClick={copy}>
            {copied ? t("users.copied") : t("users.copy")}
          </button>
        </div>

        <p className="modal-message">{t("users.temporaryPasswordHint")}</p>

        <div className="modal-actions">
          <button type="button" className="primary-button" onClick={onClose}>
            {t("users.done")}
          </button>
        </div>
      </div>
    </div>
  );
}

export default Users;
