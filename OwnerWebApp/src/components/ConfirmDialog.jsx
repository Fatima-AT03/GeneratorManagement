import { useState } from "react";

function ConfirmDialog({
  title,
  message,
  confirmLabel,
  busyLabel,
  onConfirm,
  onCancel,
  t,
}) {
  const [busy, setBusy] = useState(false);

  const handleConfirm = async () => {
    setBusy(true);

    try {
      await onConfirm();
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onCancel}>
      <div
        className="modal-box modal-box-sm"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="modal-header">
          <h3>{title}</h3>

          <button className="modal-close" onClick={onCancel}>
            ✕
          </button>
        </div>

        <p className="modal-message">{message}</p>

        <div className="modal-actions">
          <button type="button" className="secondary-button" onClick={onCancel}>
            {t("common.cancel")}
          </button>

          <button
            type="button"
            className="danger-button"
            onClick={handleConfirm}
            disabled={busy}
          >
            {busy ? busyLabel || t("common.deleting") : confirmLabel}
          </button>
        </div>
      </div>
    </div>
  );
}

export default ConfirmDialog;
