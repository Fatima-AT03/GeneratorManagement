import { useState } from "react";
import { changePassword } from "../../services/login/api";
import { saveSession } from "../../services/apiClient";
import PasswordInput from "../PasswordInput";

function PasswordCard({ t, onSessionUpdated }) {
  const [currentPassword, setCurrentPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [error, setError] = useState("");
  const [changed, setChanged] = useState(false);
  const [saving, setSaving] = useState(false);

  const handleSubmit = async (e) => {
    e.preventDefault();

    setError("");
    setChanged(false);

    if (newPassword !== confirmPassword) {
      setError(t("settings.passwordMismatch"));
      return;
    }

    setSaving(true);

    try {
      saveSession(await changePassword(currentPassword, newPassword));
      onSessionUpdated();

      setCurrentPassword("");
      setNewPassword("");
      setConfirmPassword("");
      setChanged(true);
    } catch (err) {
      console.error("Failed to change password:", err);
      setError(t("settings.changePasswordError"));
    } finally {
      setSaving(false);
    }
  };

  return (
    <form className="settings-card" onSubmit={handleSubmit}>
      <div className="settings-section-header">
        <h3>{t("settings.securityTitle")}</h3>
        <p>{t("settings.securitySubtitle")}</p>
      </div>

      <div className="form-row">
        <div className="form-group">
          <label htmlFor="current-password">{t("settings.currentPassword")}</label>
          <PasswordInput
            t={t}
            id="current-password"
            autoComplete="current-password"
            maxLength={256}
            value={currentPassword}
            onChange={(e) => setCurrentPassword(e.target.value)}
            required
          />
        </div>

        <div className="form-group">
          <label htmlFor="new-password">{t("settings.newPassword")}</label>
          <PasswordInput
            t={t}
            id="new-password"
            autoComplete="new-password"
            minLength={8}
            maxLength={72}
            value={newPassword}
            onChange={(e) => setNewPassword(e.target.value)}
            required
          />
        </div>

        <div className="form-group">
          <label htmlFor="confirm-password">{t("settings.confirmPassword")}</label>
          <PasswordInput
            t={t}
            id="confirm-password"
            autoComplete="new-password"
            minLength={8}
            maxLength={72}
            value={confirmPassword}
            onChange={(e) => setConfirmPassword(e.target.value)}
            required
          />
        </div>
      </div>

      <p className="settings-field-hint">{t("settings.passwordHint")}</p>

      {error && <div className="settings-error">{error}</div>}

      <div className="settings-actions">
        {changed && (
          <span className="settings-save-note">{t("settings.passwordChanged")}</span>
        )}

        <button type="submit" className="primary-button" disabled={saving}>
          {saving ? t("settings.changingPassword") : t("settings.changePassword")}
        </button>
      </div>
    </form>
  );
}

export default PasswordCard;
