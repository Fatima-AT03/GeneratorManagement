function Meter({ label, value, total, format = (v) => v }) {
  const pct = total > 0 ? Math.round((value / total) * 100) : 0;

  return (
    <div className="meter">
      <div className="meter-header">
        <span className="meter-label">{label}</span>
        <span className="meter-value">
          {format(value)} / {format(total)} ({pct}%)
        </span>
      </div>

      <div className="meter-track">
        <div className="meter-fill" style={{ width: `${pct}%` }} />
      </div>
    </div>
  );
}

export default Meter;
