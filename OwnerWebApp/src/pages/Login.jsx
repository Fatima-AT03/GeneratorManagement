import { useState } from "react";
import { useNavigate } from "react-router-dom";
import "../styles/login.css";
import { login, requestPasswordReset } from "../services/login/api";
import { saveSession } from "../services/apiClient";
import { useLanguage } from "../context/useLanguage";
import PasswordInput from "../components/PasswordInput";

function Login() {
  const { t } = useLanguage();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [rememberMe, setRememberMe] = useState(false);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(false);
  const [forgotMode, setForgotMode] = useState(false);
  const navigate = useNavigate();

  const handleSubmit = async (e) => {
    e.preventDefault();

    setError("");
    setLoading(true);

    try {
      const data = await login(email, password, rememberMe);

      saveSession(data);

      navigate(data.mustChangePassword ? "/settings" : "/dashboard");
    } catch (err) {
      console.error("Login error:", err);

      if (!err.status) {
        setError(t("login.errorNoConnection"));
      } else if (err.status === 401) {
        setError(t("login.errorInvalid"));
      } else if (err.status === 429) {
        setError(t("login.errorTooMany"));
      } else {
        setError(t("login.errorGeneric"));
      }
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="login-page">
      <div className="login-brand">
        <div className="brand-logo">
          <div className="login-icon">⚡</div>
          <span>
            Gen<span>Pro</span>
          </span>
        </div>

        <div className="brand-content">
          <h1>
            {t("login.headline1")}
            <br />
            <em>{t("login.headlineEm")}</em>
            <br />
            {t("login.headline2")}
          </h1>

          <p>{t("login.subtitle")}</p>
        </div>

        <div className="brand-stats">
          <div className="stat">
            <strong>3,400+</strong>
            <span>{t("login.statOperators")}</span>
          </div>

          <div className="stat">
            <strong>$2.1M</strong>
            <span>{t("login.statBilled")}</span>
          </div>

          <div className="stat">
            <strong>99.8%</strong>
            <span>{t("login.statUptime")}</span>
          </div>
        </div>
      </div>

      <div className="login-container">
        <div className="login-box">
          <div className="login-header">
            <h2>{forgotMode ? t("login.resetTitle") : t("login.welcomeBack")}</h2>
            <p>
              {forgotMode ? t("login.resetSubtitle") : t("login.signInSubtitle")}
            </p>
          </div>

          {forgotMode ? (
            <ForgotPasswordForm
              initialEmail={email}
              onBack={() => setForgotMode(false)}
              t={t}
            />
          ) : (
          <form className="login-form" onSubmit={handleSubmit}>
            <div className="form-group">
              <label>{t("common.emailAddress")}</label>

              <input
                type="email"
                placeholder="operator@example.com"
                maxLength={256}
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                required
              />
            </div>

            <div className="form-group">
              <label>{t("login.password")}</label>

              <PasswordInput
                t={t}
                placeholder={t("login.passwordPlaceholder")}
                maxLength={256}
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                required
              />
            </div>

            <div className="login-options">
              <label className="remember-me">
                <input
                  type="checkbox"
                  checked={rememberMe}
                  onChange={(e) => setRememberMe(e.target.checked)}
                />
                <span>{t("login.rememberMe")}</span>
              </label>

              <button
                type="button"
                className="forgot-password"
                onClick={() => setForgotMode(true)}
              >
                {t("login.forgotPassword")}
              </button>
            </div>

            {error && <div className="login-error">{error}</div>}

            <button type="submit" className="login-button" disabled={loading}>
              {loading ? t("login.signingIn") : t("login.signIn")}
            </button>
          </form>
          )}
        </div>
      </div>
    </div>
  );
}

function ForgotPasswordForm({ initialEmail, onBack, t }) {
  const [email, setEmail] = useState(initialEmail || "");
  const [sending, setSending] = useState(false);
  const [sent, setSent] = useState(false);
  const [error, setError] = useState("");

  const handleSubmit = async (e) => {
    e.preventDefault();

    setError("");
    setSending(true);

    try {
      await requestPasswordReset(email);
      setSent(true);
    } catch (err) {
      console.error("Password reset request failed:", err);

      if (!err.status) {
        setError(t("login.errorNoConnection"));
      } else if (err.status === 429) {
        setError(t("login.errorTooMany"));
      } else {
        setError(t("login.errorGeneric"));
      }
    } finally {
      setSending(false);
    }
  };

  if (sent) {
    return (
      <div className="login-form">
        <p className="login-notice">{t("login.resetSent")}</p>

        <button type="button" className="login-button" onClick={onBack}>
          {t("login.backToSignIn")}
        </button>
      </div>
    );
  }

  return (
    <form className="login-form" onSubmit={handleSubmit}>
      <p className="login-hint">{t("login.resetHint")}</p>

      <div className="form-group">
        <label>{t("common.emailAddress")}</label>

        <input
          type="email"
          placeholder="operator@example.com"
          maxLength={256}
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          required
          autoFocus
        />
      </div>

      {error && <div className="login-error">{error}</div>}

      <button type="submit" className="login-button" disabled={sending}>
        {sending ? t("login.resetSending") : t("login.resetSubmit")}
      </button>

      <button type="button" className="login-link-button" onClick={onBack}>
        {t("login.backToSignIn")}
      </button>
    </form>
  );
}

export default Login;
