import { useEffect, useState } from "react";
import {
  getInvoices,
  createInvoice,
  generateInvoices,
  updateInvoice,
  voidInvoice,
  deleteInvoice,
  addPayment,
  removePayment,
  getBillingSummary,
} from "../services/billing/api";
import { getSubscribers } from "../services/subscribers/api";

import Navbar from "../components/Navbar";
import ConfirmDialog from "../components/ConfirmDialog";
import { useLanguage } from "../context/useLanguage";
import "../styles/subscribers.css";
import "../styles/generators.css";
import "../styles/billing.css";

const STATUSES = ["Unpaid", "PartiallyPaid", "Paid", "Void"];
const METHODS = ["Cash", "Bank", "Other"];

function parseApiDate(value) {
  return new Date(/Z|[+-]\d\d:\d\d$/i.test(value) ? value : `${value}Z`);
}

function formatDate(value) {
  return value ? parseApiDate(value).toLocaleDateString() : "—";
}

function formatDay(value) {
  return value
    ? new Date(`${value.slice(0, 10)}T00:00:00Z`).toLocaleDateString(undefined, {
        timeZone: "UTC",
      })
    : "—";
}

function formatPeriod(value) {
  return new Date(`${value.slice(0, 7)}-01T00:00:00Z`).toLocaleDateString(
    undefined,
    { month: "long", year: "numeric", timeZone: "UTC" },
  );
}

function formatMoney(value) {
  return value == null
    ? "—"
    : Number(value).toLocaleString(undefined, {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2,
      });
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

function isOverdue(invoice) {
  return (
    (invoice.status === "Unpaid" || invoice.status === "PartiallyPaid") &&
    invoice.dueDate != null &&
    invoice.dueDate.slice(0, 10) < new Date().toISOString().slice(0, 10)
  );
}

function hasGenerator(subscriber) {
  return subscriber.generatorId != null && subscriber.ampereAllocation > 0;
}

function Billing() {
  const { t } = useLanguage();

  const [invoices, setInvoices] = useState([]);
  const [summary, setSummary] = useState(null);
  const [subscribers, setSubscribers] = useState([]);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const [statusFilter, setStatusFilter] = useState("");
  const [periodFilter, setPeriodFilter] = useState("");
  const [subscriberFilter, setSubscriberFilter] = useState("");

  const [listVersion, setListVersion] = useState(0);

  const [selectedId, setSelectedId] = useState(null);

  const [modal, setModal] = useState(null);

  const [deleteTarget, setDeleteTarget] = useState(null);

  useEffect(() => {
    let cancelled = false;

    const loadData = async () => {
      try {
        const [subscriberData, summaryData] = await Promise.all([
          getSubscribers(),
          getBillingSummary(),
        ]);

        if (cancelled) return;

        setSubscribers(
          [...subscriberData].sort((a, b) => a.fullName.localeCompare(b.fullName)),
        );
        setSummary(summaryData);
      } catch (err) {
        console.error("Failed to load billing data:", err);
        if (!cancelled) setError(t("billing.loadError"));
      }
    };

    loadData();

    return () => {
      cancelled = true;
    };
  }, [t]);

  useEffect(() => {
    let cancelled = false;

    const loadInvoices = async () => {
      const params = {};

      if (statusFilter) params.status = statusFilter;
      if (periodFilter) params.periodStart = `${periodFilter}-01`;
      if (subscriberFilter) params.subscriberId = subscriberFilter;

      try {
        const data = await getInvoices(params);

        if (!cancelled) setInvoices(data);
      } catch (err) {
        console.error("Failed to load invoices:", err);
        if (!cancelled) setError(t("billing.loadError"));
      } finally {
        if (!cancelled) setLoading(false);
      }
    };

    loadInvoices();

    return () => {
      cancelled = true;
    };
  }, [statusFilter, periodFilter, subscriberFilter, listVersion, t]);

  const refreshSummary = async () => {
    try {
      setSummary(await getBillingSummary());
    } catch (err) {
      console.error("Failed to refresh billing summary:", err);
    }
  };

  const reloadList = () => {
    setListVersion((v) => v + 1);
    refreshSummary();
  };

  const replaceInvoice = (updated) => {
    setInvoices((prev) => prev.map((i) => (i.id === updated.id ? updated : i)));
    refreshSummary();
  };

  const openInvoice = (invoice) => {
    setSelectedId(invoice.id);
    setError("");
  };

  const closeInvoice = () => {
    setSelectedId(null);
    setError("");
    setListVersion((v) => v + 1);
  };

  const clearFilters = () => {
    setStatusFilter("");
    setPeriodFilter("");
    setSubscriberFilter("");
  };

  const handleGenerate = async (data) => {
    const result = await generateInvoices(data);

    reloadList();

    return result;
  };

  const handleCreate = async (data) => {
    await createInvoice(data);

    reloadList();
    setModal(null);
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;

    try {
      await deleteInvoice(deleteTarget.id);

      setInvoices((prev) => prev.filter((i) => i.id !== deleteTarget.id));
      refreshSummary();

      if (selectedId === deleteTarget.id) {
        setSelectedId(null);
      }
    } catch (err) {
      console.error("Failed to delete invoice:", err);

      setError(err.serverMessage || t("billing.deleteError"));
    } finally {
      setDeleteTarget(null);
    }
  };

  const hasFilters = Boolean(statusFilter || periodFilter || subscriberFilter);

  const selectedInvoice = invoices.find((i) => i.id === selectedId);

  return (
    <div className="subscribers-layout">
      <Navbar />

      <main className="subscribers-page">
        {selectedInvoice ? (
          <InvoiceDetail
            key={selectedInvoice.id}
            invoice={selectedInvoice}
            error={error}
            onBack={closeInvoice}
            onChanged={replaceInvoice}
            onDelete={setDeleteTarget}
            t={t}
          />
        ) : (
          <>
            <div className="subscribers-header">
              <div>
                <h2>{t("billing.title")}</h2>

                <p>{t("billing.subtitle")}</p>
              </div>

              <div className="billing-actions">
                <button
                  className="secondary-button"
                  onClick={() => setModal("create")}
                >
                  {t("billing.createInvoice")}
                </button>

                <button
                  className="primary-button"
                  onClick={() => setModal("generate")}
                >
                  {t("billing.generate")}
                </button>
              </div>
            </div>

            <div className="generator-summary">
              <SummaryTile
                label={t("billing.outstanding")}
                value={summary ? formatMoney(summary.totalOutstanding) : "—"}
              />

              <SummaryTile
                label={t("billing.collectedThisMonth")}
                value={summary ? formatMoney(summary.collectedThisMonth) : "—"}
              />

              <SummaryTile
                label={t("billing.unpaidInvoices")}
                value={summary ? summary.unpaidCount : "—"}
              />

              <SummaryTile
                label={t("billing.overdue")}
                value={summary ? summary.overdueCount : "—"}
                danger={summary?.overdueCount > 0}
              />
            </div>

            {(invoices.length > 0 || hasFilters) && (
              <div className="subscribers-toolbar">
                <select
                  className="building-filter"
                  value={statusFilter}
                  onChange={(e) => setStatusFilter(e.target.value)}
                >
                  <option value="">{t("billing.allStatuses")}</option>

                  {STATUSES.map((status) => (
                    <option key={status} value={status}>
                      {t(`billing.status${status}`)}
                    </option>
                  ))}
                </select>

                <input
                  type="month"
                  className="subscribers-search billing-period-filter"
                  value={periodFilter}
                  onChange={(e) => setPeriodFilter(e.target.value)}
                  aria-label={t("billing.period")}
                  title={t("billing.period")}
                />

                <select
                  className="building-filter"
                  value={subscriberFilter}
                  onChange={(e) => setSubscriberFilter(e.target.value)}
                >
                  <option value="">{t("billing.allSubscribers")}</option>

                  {subscribers.map((subscriber) => (
                    <option key={subscriber.id} value={subscriber.id}>
                      {subscriber.fullName}
                    </option>
                  ))}
                </select>

                {hasFilters && (
                  <button className="secondary-button" onClick={clearFilters}>
                    {t("billing.clearFilters")}
                  </button>
                )}
              </div>
            )}

            {error && <div className="subscribers-error">{error}</div>}

            {loading ? (
              <div className="subscribers-empty">{t("billing.loading")}</div>
            ) : invoices.length === 0 && !hasFilters ? (
              <div className="buildings-empty">
                <div className="empty-building-icon">▤</div>

                <h3>{t("billing.noneYet")}</h3>

                <p>{t("billing.noneYetHint")}</p>

                <button
                  className="primary-button"
                  onClick={() => setModal("generate")}
                >
                  {t("billing.generate")}
                </button>
              </div>
            ) : invoices.length === 0 ? (
              <div className="subscribers-empty">{t("billing.noneMatch")}</div>
            ) : (
              <div className="subscribers-table-wrap">
                <table className="subscribers-table">
                  <thead>
                    <tr>
                      <th>{t("billing.subscriber")}</th>
                      <th>{t("billing.period")}</th>
                      <th>{t("billing.amount")}</th>
                      <th>{t("billing.amountDue")}</th>
                      <th>{t("billing.dueDate")}</th>
                      <th>{t("billing.status")}</th>
                    </tr>
                  </thead>

                  <tbody>
                    {invoices.map((invoice) => (
                      <InvoiceRow
                        key={invoice.id}
                        invoice={invoice}
                        onOpen={() => openInvoice(invoice)}
                        t={t}
                      />
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </>
        )}

        {modal === "generate" && (
          <GenerateModal
            onClose={() => setModal(null)}
            onGenerate={handleGenerate}
            t={t}
          />
        )}

        {modal === "create" && (
          <InvoiceModal
            subscribers={subscribers}
            onClose={() => setModal(null)}
            onSave={handleCreate}
            t={t}
          />
        )}

        {deleteTarget && (
          <ConfirmDialog
            title={t("billing.deleteTitle")}
            message={t("billing.deleteConfirm", {
              name: deleteTarget.subscriberName,
              period: formatPeriod(deleteTarget.periodStart),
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

function SummaryTile({ label, value, note, danger }) {
  return (
    <div className="summary-tile">
      <span className="summary-tile-label">{label}</span>

      <strong className={`summary-tile-value${danger ? " billing-overdue" : ""}`}>
        {value}
      </strong>

      {note && <span className="summary-tile-note">{note}</span>}
    </div>
  );
}

function StatusPill({ status, t }) {
  return (
    <span className={`status-badge invoice-status-${status}`}>
      {t(`billing.status${status}`)}
    </span>
  );
}

function DueDate({ invoice, t }) {
  const overdue = isOverdue(invoice);

  return (
    <span
      className={overdue ? "billing-overdue" : undefined}
      title={overdue ? t("billing.overdue") : undefined}
    >
      {formatDay(invoice.dueDate)}
    </span>
  );
}

function InvoiceRow({ invoice, onOpen, t }) {
  return (
    <tr className="invoice-row" onClick={onOpen}>
      <td>
        <button type="button" className="invoice-link" onClick={onOpen}>
          {invoice.subscriberName}
        </button>
      </td>
      <td className="invoice-period">{formatPeriod(invoice.periodStart)}</td>
      <td className="numeric-cell">{formatMoney(invoice.amount)}</td>
      <td className="numeric-cell">
        {invoice.status === "Void" ? "—" : formatMoney(invoice.amountDue)}
      </td>
      <td>
        <DueDate invoice={invoice} t={t} />
      </td>
      <td>
        <StatusPill status={invoice.status} t={t} />
      </td>
    </tr>
  );
}

function InvoiceDetail({ invoice, error, onBack, onChanged, onDelete, t }) {
  const [showPaymentModal, setShowPaymentModal] = useState(false);
  const [showEditModal, setShowEditModal] = useState(false);

  const [confirmVoid, setConfirmVoid] = useState(false);
  const [paymentToRemove, setPaymentToRemove] = useState(null);

  const [actionError, setActionError] = useState("");

  const isVoid = invoice.status === "Void";
  const hasPayments = invoice.payments.length > 0;
  const canPay = !isVoid && invoice.amountDue > 0;
  const canDelete = invoice.status === "Unpaid" && !hasPayments;

  const handleAddPayment = async (data) => {
    onChanged(await addPayment(invoice.id, data));

    setActionError("");
    setShowPaymentModal(false);
  };

  const handleEdit = async (data) => {
    onChanged(await updateInvoice(invoice.id, data));

    setActionError("");
    setShowEditModal(false);
  };

  const handleVoid = async () => {
    try {
      onChanged(await voidInvoice(invoice.id));

      setActionError("");
    } catch (err) {
      console.error("Failed to void invoice:", err);

      setActionError(err.serverMessage || t("billing.voidError"));
    } finally {
      setConfirmVoid(false);
    }
  };

  const handleRemovePayment = async () => {
    if (!paymentToRemove) return;

    try {
      onChanged(await removePayment(invoice.id, paymentToRemove.id));

      setActionError("");
    } catch (err) {
      console.error("Failed to remove payment:", err);

      setActionError(err.serverMessage || t("billing.removePaymentError"));
    } finally {
      setPaymentToRemove(null);
    }
  };

  const period = formatPeriod(invoice.periodStart);

  return (
    <>
      <div className="subscribers-header">
        <div>
          <button type="button" className="generator-back" onClick={onBack}>
            {t("billing.backToInvoices")}
          </button>

          <h2 className="generator-title">
            {invoice.subscriberName}

            <StatusPill status={invoice.status} t={t} />
          </h2>

          <p>{period}</p>
        </div>

        <div className="billing-actions">
          {canPay && (
            <button
              className="primary-button"
              onClick={() => setShowPaymentModal(true)}
            >
              {t("billing.recordPayment")}
            </button>
          )}

          {!isVoid && (
            <button
              className="secondary-button"
              onClick={() => setShowEditModal(true)}
            >
              {t("billing.editInvoice")}
            </button>
          )}

          {!isVoid && (
            <span
              className="billing-tooltip-wrap"
              title={hasPayments ? t("billing.voidDisabled") : undefined}
            >
              <button
                className="secondary-button"
                disabled={hasPayments}
                onClick={() => setConfirmVoid(true)}
              >
                {t("billing.voidInvoice")}
              </button>
            </span>
          )}

          {canDelete && (
            <button className="danger-button" onClick={() => onDelete(invoice)}>
              {t("common.delete")}
            </button>
          )}
        </div>
      </div>

      {error && <div className="subscribers-error">{error}</div>}

      {actionError && <div className="subscribers-error">{actionError}</div>}

      <div className="generator-summary">
        <SummaryTile
          label={t("billing.amount")}
          value={formatMoney(invoice.amount)}
          note={
            invoice.ratePerAmp != null
              ? t("billing.ampsAtRate", {
                  amps: formatMoney(invoice.ampereAllocation),
                  rate: formatMoney(invoice.ratePerAmp),
                  generator: invoice.generatorName || "—",
                })
              : t("billing.manual")
          }
        />

        <SummaryTile
          label={t("billing.amountPaid")}
          value={formatMoney(invoice.amountPaid)}
        />

        <SummaryTile
          label={t("billing.amountDue")}
          value={isVoid ? "—" : formatMoney(invoice.amountDue)}
        />

        <SummaryTile
          label={t("billing.dueDate")}
          value={<DueDate invoice={invoice} t={t} />}
          note={`${t("billing.issuedAt")} ${formatDate(invoice.issuedAt)}`}
        />
      </div>

      {invoice.notes && <p className="invoice-notes">{invoice.notes}</p>}

      <div className="generator-tab-toolbar">
        <h3 className="billing-section-title">{t("billing.payments")}</h3>
      </div>

      <div className="subscribers-table-wrap">
        {!hasPayments ? (
          <div className="subscribers-empty">{t("billing.noPayments")}</div>
        ) : (
          <table className="subscribers-table">
            <thead>
              <tr>
                <th>{t("billing.paymentDate")}</th>
                <th>{t("billing.amount")}</th>
                <th>{t("billing.paymentMethod")}</th>
                <th>{t("subscribers.notes")}</th>
                <th>{t("generators.recordedBy")}</th>
                <th className="actions-col"></th>
              </tr>
            </thead>

            <tbody>
              {invoice.payments.map((payment) => (
                <tr key={payment.id}>
                  <td>{formatDate(payment.paidAt)}</td>
                  <td className="numeric-cell">{formatMoney(payment.amount)}</td>
                  <td>{t(`billing.method${payment.method}`)}</td>
                  <td className="log-notes">{payment.notes || "—"}</td>
                  <td>{payment.recordedByName || "—"}</td>
                  <td className="actions-col">
                    <button
                      className="icon-action icon-action-danger"
                      title={t("billing.removePayment")}
                      onClick={() => setPaymentToRemove(payment)}
                    >
                      ✕
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>

      {showPaymentModal && (
        <PaymentModal
          invoice={invoice}
          onClose={() => setShowPaymentModal(false)}
          onSave={handleAddPayment}
          t={t}
        />
      )}

      {showEditModal && (
        <EditInvoiceModal
          invoice={invoice}
          onClose={() => setShowEditModal(false)}
          onSave={handleEdit}
          t={t}
        />
      )}

      {confirmVoid && (
        <ConfirmDialog
          title={t("billing.voidTitle")}
          message={t("billing.voidConfirm", {
            name: invoice.subscriberName,
            period,
          })}
          confirmLabel={t("billing.voidInvoice")}
          busyLabel={t("billing.voiding")}
          onConfirm={handleVoid}
          onCancel={() => setConfirmVoid(false)}
          t={t}
        />
      )}

      {paymentToRemove && (
        <ConfirmDialog
          title={t("billing.removePaymentTitle")}
          message={t("billing.removePaymentConfirm", {
            amount: formatMoney(paymentToRemove.amount),
            date: formatDate(paymentToRemove.paidAt),
          })}
          confirmLabel={t("billing.removePayment")}
          onConfirm={handleRemovePayment}
          onCancel={() => setPaymentToRemove(null)}
          t={t}
        />
      )}
    </>
  );
}

function GenerateModal({ onClose, onGenerate, t }) {
  const [period, setPeriod] = useState(todayInput().slice(0, 7));

  const [dueDate, setDueDate] = useState("");

  const [saving, setSaving] = useState(false);

  const [formError, setFormError] = useState("");

  const [result, setResult] = useState(null);

  const handleSubmit = async (e) => {
    e.preventDefault();

    setFormError("");
    setSaving(true);

    try {
      setResult(
        await onGenerate({
          periodStart: `${period}-01`,
          dueDate: dueDate || null,
        }),
      );
    } catch (err) {
      console.error(err);

      setFormError(err.serverMessage || t("billing.generateError"));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-box" onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h3>{t("billing.generateTitle")}</h3>

          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        {result ? (
          <>
            <p className="modal-message">
              {t("billing.generateResult", {
                created: result.created,
                skipped: result.skipped,
              })}
            </p>

            {result.unbillable?.length > 0 && (
              <div className="billing-unbillable">
                <p className="billing-unbillable-title">
                  {t("billing.unbillableTitle", {
                    count: result.unbillable.length,
                  })}
                </p>

                <ul>
                  {result.unbillable.map((subscriber) => (
                    <li key={subscriber.id}>
                      <span>{subscriber.fullName}</span>

                      <small>
                        {t(`billing.unbillableReason.${subscriber.reason}`)}
                      </small>
                    </li>
                  ))}
                </ul>
              </div>
            )}

            <div className="modal-actions">
              <button type="button" className="primary-button" onClick={onClose}>
                {t("billing.done")}
              </button>
            </div>
          </>
        ) : (
          <form onSubmit={handleSubmit}>
            <p className="modal-message">{t("billing.generateHint")}</p>

            <div className="form-row">
              <div className="form-group">
                <label>{t("billing.period")}</label>

                <input
                  type="month"
                  value={period}
                  onChange={(e) => setPeriod(e.target.value)}
                  pattern="\d{4}-\d{2}"
                  placeholder="YYYY-MM"
                  required
                />
              </div>

              <div className="form-group">
                <label>{t("billing.dueDate")}</label>

                <input
                  type="date"
                  value={dueDate}
                  onChange={(e) => setDueDate(e.target.value)}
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
                {saving ? t("billing.generating") : t("billing.generate")}
              </button>
            </div>
          </form>
        )}
      </div>
    </div>
  );
}

function PaymentModal({ invoice, onClose, onSave, t }) {
  const [amount, setAmount] = useState(invoice.amountDue.toFixed(2));

  const [date, setDate] = useState(todayInput());

  const [method, setMethod] = useState(METHODS[0]);

  const [notes, setNotes] = useState("");

  const [saving, setSaving] = useState(false);

  const [formError, setFormError] = useState("");

  const handleSubmit = async (e) => {
    e.preventDefault();

    setFormError("");
    setSaving(true);

    try {
      await onSave({
        paidAt: dateInputToApi(date),
        amount: Number(amount),
        method,
        notes: notes || null,
      });
    } catch (err) {
      console.error(err);

      setFormError(err.serverMessage || t("billing.paymentError"));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-box" onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h3>{t("billing.recordPaymentTitle")}</h3>

          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit}>
          <div className="form-row">
            <div className="form-group">
              <label>{t("billing.amount")}</label>

              <input
                type="number"
                min="0.01"
                max={invoice.amountDue}
                step="0.01"
                value={amount}
                onChange={(e) => setAmount(e.target.value)}
                required
              />

              <p className="form-hint">
                {t("billing.dueHint", { amount: formatMoney(invoice.amountDue) })}
              </p>
            </div>

            <div className="form-group">
              <label>{t("billing.paymentDate")}</label>

              <input
                type="date"
                value={date}
                max={todayInput()}
                onChange={(e) => setDate(e.target.value)}
                required
              />
            </div>
          </div>

          <div className="form-group">
            <label>{t("billing.paymentMethod")}</label>

            <select value={method} onChange={(e) => setMethod(e.target.value)}>
              {METHODS.map((option) => (
                <option key={option} value={option}>
                  {t(`billing.method${option}`)}
                </option>
              ))}
            </select>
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

function EditInvoiceModal({ invoice, onClose, onSave, t }) {
  const amountLocked = invoice.payments.length > 0;

  const [amount, setAmount] = useState(invoice.amount.toFixed(2));
  const [dueDate, setDueDate] = useState(
    invoice.dueDate ? invoice.dueDate.slice(0, 10) : "",
  );
  const [notes, setNotes] = useState(invoice.notes || "");

  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState("");

  const handleSubmit = async (e) => {
    e.preventDefault();

    setFormError("");
    setSaving(true);

    try {
      await onSave({
        amount: Number(amount),
        dueDate: dueDate || null,
        notes: notes || null,
      });
    } catch (err) {
      console.error(err);

      setFormError(err.serverMessage || t("billing.editError"));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-box" onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h3>{t("billing.editInvoiceTitle")}</h3>

          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit}>
          <div className="form-group">
            <label>{t("billing.amount")}</label>

            <input
              type="number"
              min="0.01"
              step="0.01"
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
              disabled={amountLocked}
              required
            />

            {amountLocked && (
              <p className="form-hint">{t("billing.amountLocked")}</p>
            )}
          </div>

          <div className="form-group">
            <label>{t("billing.dueDate")}</label>

            <input
              type="date"
              value={dueDate}
              onChange={(e) => setDueDate(e.target.value)}
            />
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

function InvoiceModal({ subscribers, onClose, onSave, t }) {
  const [subscriberId, setSubscriberId] = useState("");

  const [period, setPeriod] = useState(todayInput().slice(0, 7));

  const [amount, setAmount] = useState("");

  const [dueDate, setDueDate] = useState("");

  const [notes, setNotes] = useState("");

  const [saving, setSaving] = useState(false);

  const [formError, setFormError] = useState("");

  const handleSubmit = async (e) => {
    e.preventDefault();

    setFormError("");
    setSaving(true);

    try {
      await onSave({
        subscriberId: Number(subscriberId),
        periodStart: `${period}-01`,
        amount: Number(amount),
        dueDate: dueDate || null,
        notes: notes || null,
      });
    } catch (err) {
      console.error(err);

      setFormError(err.serverMessage || t("billing.saveError"));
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
          <h3>{t("billing.createInvoiceTitle")}</h3>

          <button className="modal-close" onClick={onClose}>
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit}>
          <div className="form-group">
            <label>{t("billing.subscriber")}</label>

            <select
              value={subscriberId}
              onChange={(e) => setSubscriberId(e.target.value)}
              required
            >
              <option value="">{t("billing.selectSubscriber")}</option>

              {subscribers.map((subscriber) => (
                <option key={subscriber.id} value={subscriber.id}>
                  {[
                    subscriber.fullName,
                    !subscriber.isActive && t("common.inactive"),
                    !hasGenerator(subscriber) && t("billing.noGenerator"),
                  ]
                    .filter(Boolean)
                    .join(" — ")}
                </option>
              ))}
            </select>
          </div>

          <div className="form-row">
            <div className="form-group">
              <label>{t("billing.period")}</label>

              <input
                type="month"
                value={period}
                onChange={(e) => setPeriod(e.target.value)}
                pattern="\d{4}-\d{2}"
                placeholder="YYYY-MM"
                required
              />
            </div>

            <div className="form-group">
              <label>{t("billing.amount")}</label>

              <input
                type="number"
                min="0.01"
                step="0.01"
                value={amount}
                onChange={(e) => setAmount(e.target.value)}
                required
              />
            </div>
          </div>

          <p className="form-hint billing-form-hint">
            {t("billing.oneInvoicePerMonth")}
          </p>

          <div className="form-group">
            <label>{t("billing.dueDate")}</label>

            <input
              type="date"
              value={dueDate}
              onChange={(e) => setDueDate(e.target.value)}
            />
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

export default Billing;
