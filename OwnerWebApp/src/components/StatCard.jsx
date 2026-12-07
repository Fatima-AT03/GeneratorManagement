// A headline number with its label. `hint` adds a muted line of context; `tone`
// ("warning" | "critical") tints the value when the number needs attention.
function StatCard({ label, value, hint, tone }) {
  return (
    <div className={`stat-card ${tone ? `stat-card-${tone}` : ""}`}>
      <strong>{value}</strong>
      <span>{label}</span>
      {hint && <small className="stat-card-hint">{hint}</small>}
    </div>
  );
}

export default StatCard;
