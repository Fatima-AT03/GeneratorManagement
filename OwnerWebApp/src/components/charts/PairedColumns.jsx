import { useRef, useState } from "react";

const WIDTH = 640;
const HEIGHT = 220;
const PAD_LEFT = 48;
const PAD_RIGHT = 8;
const PAD_TOP = 12;
const PAD_BOTTOM = 24;
const GAP = 2;
const RADIUS = 4;

function niceCeil(n) {
  if (n <= 0) return 1;
  const magnitude = Math.pow(10, Math.floor(Math.log10(n)));
  const steps = [1, 2, 2.5, 5, 10];
  const step = steps.find((s) => s * magnitude >= n) ?? 10;
  return step * magnitude;
}

// A column with a rounded top, anchored flat on the baseline.
function columnPath(x, y, w, base) {
  const h = base - y;
  if (h <= 0) return "";
  const r = Math.min(RADIUS, h, w / 2);
  return `M${x},${base} V${y + r} Q${x},${y} ${x + r},${y} H${x + w - r} Q${x + w},${y} ${x + w},${y + r} V${base} Z`;
}

/**
 * Two series side by side per category (e.g. billed vs collected per month).
 * `series` is [{ key, label }, { key, label }]; each datum is { label, [key]: number }.
 */
function PairedColumns({ data, series, format = (v) => v, compact = format, caption }) {
  const svgRef = useRef(null);
  const [hoverIndex, setHoverIndex] = useState(null);

  const plotWidth = WIDTH - PAD_LEFT - PAD_RIGHT;
  const plotHeight = HEIGHT - PAD_TOP - PAD_BOTTOM;
  const base = PAD_TOP + plotHeight;

  const maxValue = niceCeil(
    Math.max(0, ...data.flatMap((d) => series.map((s) => d[s.key] || 0))),
  );

  const band = data.length > 0 ? plotWidth / data.length : plotWidth;
  const groupWidth = Math.min(band * 0.64, 56);
  const barWidth = (groupWidth - GAP) / 2;

  const yFor = (v) => PAD_TOP + plotHeight - (v / maxValue) * plotHeight;
  const bandStart = (i) => PAD_LEFT + i * band;

  const ticks = [0, 0.5, 1].map((f) => maxValue * f);
  const everyNth = Math.ceil(data.length / 12);

  const handlePointerMove = (e) => {
    const rect = svgRef.current.getBoundingClientRect();
    const relX = ((e.clientX - rect.left) / rect.width) * WIDTH;
    const i = Math.floor((relX - PAD_LEFT) / band);
    setHoverIndex(i >= 0 && i < data.length ? i : null);
  };

  return (
    <div className="paired-columns">
      <div className="chart-legend">
        {series.map((s, i) => (
          <span key={s.key} className="chart-legend-item">
            <span className={`chart-swatch series-${i + 1}`} aria-hidden="true" />
            {s.label}
          </span>
        ))}
      </div>

      <div className="paired-columns-plot">
        <svg
          ref={svgRef}
          viewBox={`0 0 ${WIDTH} ${HEIGHT}`}
          className="paired-columns-svg"
          onPointerMove={handlePointerMove}
          onPointerLeave={() => setHoverIndex(null)}
          role="img"
          aria-label={caption}
        >
          {ticks.map((tick) => (
            <g key={tick}>
              <line
                x1={PAD_LEFT}
                x2={WIDTH - PAD_RIGHT}
                y1={yFor(tick)}
                y2={yFor(tick)}
                className="trend-line-grid"
              />
              <text
                x={PAD_LEFT - 8}
                y={yFor(tick) + 4}
                className="trend-line-tick paired-columns-ytick"
              >
                {compact(tick)}
              </text>
            </g>
          ))}

          {hoverIndex !== null && (
            <rect
              x={bandStart(hoverIndex)}
              y={PAD_TOP}
              width={band}
              height={plotHeight}
              className="paired-columns-hover"
            />
          )}

          {data.map((d, i) => {
            const x0 = bandStart(i) + (band - groupWidth) / 2;

            return (
              <g key={d.label}>
                {series.map((s, j) => (
                  <path
                    key={s.key}
                    d={columnPath(
                      x0 + j * (barWidth + GAP),
                      yFor(d[s.key] || 0),
                      barWidth,
                      base,
                    )}
                    className={`paired-columns-bar series-${j + 1}`}
                  />
                ))}

                {i % everyNth === 0 && (
                  <text
                    x={bandStart(i) + band / 2}
                    y={HEIGHT - 6}
                    className="trend-line-tick trend-line-xtick"
                  >
                    {d.label}
                  </text>
                )}
              </g>
            );
          })}

          <line
            x1={PAD_LEFT}
            x2={WIDTH - PAD_RIGHT}
            y1={base}
            y2={base}
            className="paired-columns-baseline"
          />
        </svg>

        {hoverIndex !== null && (
          <div
            className="trend-line-tooltip paired-columns-tooltip"
            style={{
              left: `${((bandStart(hoverIndex) + band / 2) / WIDTH) * 100}%`,
            }}
          >
            <strong>{data[hoverIndex].label}</strong>
            {series.map((s, j) => (
              <span key={s.key} className="paired-columns-tooltip-row">
                <span className={`chart-swatch series-${j + 1}`} aria-hidden="true" />
                {s.label}: <strong>{format(data[hoverIndex][s.key] || 0)}</strong>
              </span>
            ))}
          </div>
        )}
      </div>

      <table className="sr-only-table">
        <caption>{caption}</caption>
        <thead>
          <tr>
            <th scope="col">{caption}</th>
            {series.map((s) => (
              <th key={s.key} scope="col">
                {s.label}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {data.map((d) => (
            <tr key={d.label}>
              <th scope="row">{d.label}</th>
              {series.map((s) => (
                <td key={s.key}>{format(d[s.key] || 0)}</td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export default PairedColumns;
