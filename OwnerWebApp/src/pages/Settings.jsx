import { useRef, useState } from "react";
import Navbar from "../components/Navbar";
import PasswordCard from "../components/settings/PasswordCard";
import { useLanguage } from "../context/useLanguage";
import { avatarSrc, saveSession } from "../services/apiClient";
import { updateProfile, uploadAvatar } from "../services/login/api";
import "../styles/settings.css";

const LANGUAGES = [
  { code: "en", label: "English" },
  { code: "ar", label: "العربية" },
  { code: "fr", label: "Français" },
];

const MAX_AVATAR_BYTES = 2 * 1024 * 1024;
const ALLOWED_AVATAR_TYPES = ["image/png", "image/jpeg"];

const readMustChangePassword = () =>
  localStorage.getItem("mustChangePassword") === "true";

function Settings() {
  const { language, setLanguage, t } = useLanguage();

  const [theme, setTheme] = useState(
    () => localStorage.getItem("theme") || "light",
  );

  const [fullName, setFullName] = useState(
    localStorage.getItem("fullName") || "",
  );
  const email = localStorage.getItem("email") || "";
  const role = localStorage.getItem("role") || "";

  const [phone, setPhone] = useState(localStorage.getItem("phone") || "");

  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);
  const [saveError, setSaveError] = useState("");

  const [avatarUrl, setAvatarUrl] = useState(
    localStorage.getItem("avatarUrl") || "",
  );
  const [avatarPreview, setAvatarPreview] = useState(null);
  const [uploadingAvatar, setUploadingAvatar] = useState(false);
  const [avatarError, setAvatarError] = useState("");
  const fileInputRef = useRef(null);

  const [mustChangePassword, setMustChangePassword] = useState(
    readMustChangePassword,
  );
  const [passwordFirst] = useState(readMustChangePassword);

  const handleThemeChange = (mode) => {
    setTheme(mode);
    localStorage.setItem("theme", mode);
    document.documentElement.setAttribute("data-theme", mode);
  };

  const handleAvatarPick = () => {
    fileInputRef.current?.click();
  };

  const handleAvatarChange = async (e) => {
    const file = e.target.files?.[0];
    e.target.value = "";
    if (!file) return;

    setAvatarError("");

    if (!ALLOWED_AVATAR_TYPES.includes(file.type)) {
      setAvatarError(t("settings.avatarError"));
      return;
    }

    if (file.size > MAX_AVATAR_BYTES) {
      setAvatarError(t("settings.avatarError"));
      return;
    }

    const reader = new FileReader();
    reader.onload = () => setAvatarPreview(reader.result);
    reader.readAsDataURL(file);

    setUploadingAvatar(true);

    try {
      const result = await uploadAvatar(file);
      saveSession(result);
      setAvatarUrl(result.avatarUrl || "");
    } catch (err) {
      console.error("Failed to upload avatar:", err);
      setAvatarError(t("settings.avatarError"));
    } finally {
      setUploadingAvatar(false);
      setAvatarPreview(null);
    }
  };

  const handleSave = async (e) => {
    e.preventDefault();

    setSaveError("");
    setSaved(false);
    setSaving(true);

    try {
      const result = await updateProfile(fullName.trim(), phone.trim());
      saveSession(result);
      setFullName(result.fullName);
      setPhone(result.phone || "");
      setSaved(true);
      setTimeout(() => setSaved(false), 2500);
    } catch (err) {
      console.error("Failed to update profile:", err);
      setSaveError(t("settings.saveError"));
    } finally {
      setSaving(false);
    }
  };

  const handleCancel = () => {
    setFullName(localStorage.getItem("fullName") || "");
    setPhone(localStorage.getItem("phone") || "");
    setSaveError("");
  };

  const passwordSection = (
    <div className="settings-body settings-security">
      <PasswordCard
        t={t}
        onSessionUpdated={() => setMustChangePassword(readMustChangePassword())}
      />
    </div>
  );

  const avatarImage = avatarPreview || avatarSrc(avatarUrl);

  return (
    <div className="settings-layout">
      <Navbar />

      <main className="settings-page">
        <div className="settings-header">
          <h2>{t("settings.title")}</h2>
          <p>{t("settings.subtitle")}</p>
        </div>

        {mustChangePassword && (
          <div className="settings-notice">{t("settings.mustChangePassword")}</div>
        )}

        {passwordFirst && passwordSection}

        <div className="settings-body">
          <form className="settings-card" onSubmit={handleSave}>
            <div className="settings-section-header">
              <h3>{t("settings.profileInfo")}</h3>
              <p>{t("settings.profileInfoSubtitle")}</p>
            </div>

            <div className="avatar-row">
              <div className="avatar-circle">
                {avatarImage ? (
                  <img
                    src={avatarImage}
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

              <div className="avatar-meta">
                <p>{t("settings.photoHint")}</p>

                <input
                  type="file"
                  accept="image/png, image/jpeg"
                  ref={fileInputRef}
                  onChange={handleAvatarChange}
                  hidden
                />

                <button
                  type="button"
                  className="secondary-button small"
                  onClick={handleAvatarPick}
                  disabled={uploadingAvatar}
                >
                  {uploadingAvatar
                    ? t("settings.uploadingPhoto")
                    : t("settings.changePhoto")}
                </button>

                {avatarError && (
                  <div className="settings-error">{avatarError}</div>
                )}
              </div>
            </div>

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
                <label>{t("common.emailAddress")}</label>
                <input type="email" value={email} disabled />
              </div>
            </div>

            <div className="form-row">
              <div className="form-group">
                <label>{t("common.phoneNumber")}</label>
                <input
                  type="tel"
                  value={phone}
                  onChange={(e) => setPhone(e.target.value)}
                />
              </div>

              <div className="form-group">
                <label>{t("common.role")}</label>
                <input type="text" value={role} disabled />
              </div>
            </div>

            <div className="settings-actions settings-card-actions">
              {saveError && (
                <span className="settings-error">{saveError}</span>
              )}

              {saved && (
                <span className="settings-save-note">{t("settings.saved")}</span>
              )}

              <button
                type="button"
                className="secondary-button"
                onClick={handleCancel}
                disabled={saving}
              >
                {t("common.cancel")}
              </button>

              <button type="submit" className="primary-button" disabled={saving}>
                {saving ? t("common.saving") : t("common.saveChanges")}
              </button>
            </div>
          </form>

          <section className="settings-card">
            <div className="settings-section-header">
              <h3>{t("settings.appearance")}</h3>
              <p>{t("settings.appearanceSubtitle")}</p>
            </div>

            <div className="theme-row">
              <div className="theme-row-label">
                <strong>{t("settings.theme")}</strong>
                <span>{t("settings.themeSubtitle")}</span>
              </div>

              <div className="theme-toggle">
                <button
                  type="button"
                  className={`theme-option ${theme === "light" ? "active" : ""}`}
                  onClick={() => handleThemeChange("light")}
                >
                  <span className="theme-option-icon">
                    <svg
                      width="16"
                      height="16"
                      viewBox="0 0 24 24"
                      fill="none"
                      stroke="currentColor"
                      strokeWidth="1.8"
                    >
                      <circle cx="12" cy="12" r="4.5" />
                      <path d="M12 2.5v2.5M12 19v2.5M4.2 4.2l1.8 1.8M18 18l1.8 1.8M2.5 12H5M19 12h2.5M4.2 19.8 6 18M18 6l1.8-1.8" />
                    </svg>
                  </span>
                  <span>{t("settings.light")}</span>
                </button>

                <button
                  type="button"
                  className={`theme-option ${theme === "dark" ? "active" : ""}`}
                  onClick={() => handleThemeChange("dark")}
                >
                  <span className="theme-option-icon">
                    <svg
                      width="16"
                      height="16"
                      viewBox="0 0 24 24"
                      fill="none"
                      stroke="currentColor"
                      strokeWidth="1.8"
                    >
                      <path d="M20 14.5A8.5 8.5 0 1 1 9.5 4a7 7 0 0 0 10.5 10.5z" />
                    </svg>
                  </span>
                  <span>{t("settings.dark")}</span>
                </button>
              </div>
            </div>

            <div className="language-row">
              <div className="language-row-label">
                <strong>{t("settings.language")}</strong>
                <span>{t("settings.languageSubtitle")}</span>
              </div>

              <div className="language-toggle">
                {LANGUAGES.map((lng) => (
                  <button
                    key={lng.code}
                    type="button"
                    className={`language-option ${language === lng.code ? "active" : ""}`}
                    onClick={() => setLanguage(lng.code)}
                  >
                    {lng.label}
                  </button>
                ))}
              </div>
            </div>
          </section>
        </div>

        {!passwordFirst && passwordSection}
      </main>
    </div>
  );
}

export default Settings;
