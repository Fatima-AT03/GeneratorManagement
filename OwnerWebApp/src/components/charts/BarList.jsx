import { useState } from "react";

function BarList({ data, valueLabel, format = (v) => v, className = "" }) {
  const [hovered, setHovered] = useState(null);
  const max = Math.max(1, ...data.map((d) => d.value));

  return (
    <div className={`bar-list ${className}`}>
      {data.map((d, i) => (
        <div
          key={d.label}
          className={`bar-row ${hovered === i ? "hovered" : ""}`}
          onPointerEnter={() => setHovered(i)}
          onPointerLeave={() => setHovered(null)}
          onFocus={() => setHovered(i)}
          onBlur={() => setHovered(null)}
          tabIndex={0}
        >
          <span className="bar-row-label">{d.label}</span>

          <div className="bar-row-track">
            <div
              className="bar-row-fill"
              style={{ width: `${(d.value / max) * 100}%` }}
            />
          </div>

          <span className="bar-row-value">{format(d.value)}</span>

          {hovered === i && (
            <div className="bar-tooltip">
              <strong>{format(d.value)}</strong> {valueLabel} — {d.label}
            </div>
          )}
        </div>
      ))}
    </div>
  );
}

export default BarList;
