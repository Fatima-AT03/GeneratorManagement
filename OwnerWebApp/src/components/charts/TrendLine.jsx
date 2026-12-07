import { useRef, useState } from "react";

const WIDTH = 640;
const HEIGHT = 200;
const PAD_LEFT = 32;
const PAD_BOTTOM = 24;
const PAD_TOP = 16;
const PAD_RIGHT = 12;

function niceCeil(n) {
  if (n <= 5) return 5;
  const magnitude = Math.pow(10, Math.floor(Math.log10(n)));
  return Math.ceil(n / magnitude) * magnitude;
}

function TrendLine({ data, seriesLabel, tableCaption }) {
  const svgRef = useRef(null);
  const [hoverIndex, setHoverIndex] = useState(null);

  const plotWidth = WIDTH - PAD_LEFT - PAD_RIGHT;
  const plotHeight = HEIGHT - PAD_TOP - PAD_BOTTOM;

  const maxValue = niceCeil(Math.max(1, ...data.map((d) => d.value)));

  const xFor = (i) =>
    PAD_LEFT + (data.length === 1 ? 0 : (i / (data.length - 1)) * plotWidth);

  const yFor = (v) => PAD_TOP + plotHeight - (v / maxValue) * plotHeight;

  const points = data.map((d, i) => [xFor(i), yFor(d.value)]);

  const linePath = points
    .map(([x, y], i) => `${i === 0 ? "M" : "L"}${x},${y}`)
    .join(" ");

  const areaPath =
    points.length > 0
      ? `${linePath} L${points[points.length - 1][0]},${PAD_TOP + plotHeight} L${points[0][0]},${PAD_TOP + plotHeight} Z`
      : "";

  const yTicks = [0, 0.5, 1].map((f) => Math.round(maxValue * f));

  const handlePointerMove = (e) => {
    const rect = svgRef.current.getBoundingClientRect();
    const relX = ((e.clientX - rect.left) / rect.width) * WIDTH;

    let nearest = 0;
    let nearestDist = Infinity;

    points.forEach(([x], i) => {
      const dist = Math.abs(x - relX);
      if (dist < nearestDist) {
        nearestDist = dist;
        nearest = i;
      }
    });

    setHoverIndex(nearest);
  };

  const last = data[data.length - 1];

  return (
    <div className="trend-line">
      <svg
        ref={svgRef}
        viewBox={`0 0 ${WIDTH} ${HEIGHT}`}
        className="trend-line-svg"
        onPointerMove={handlePointerMove}
        onPointerLeave={() => setHoverIndex(null)}
      >
        {yTicks.map((tick) => {
          const y = yFor(tick);
          return (
            <g key={tick}>
              <line
                x1={PAD_LEFT}
                x2={WIDTH - PAD_RIGHT}
                y1={y}
                y2={y}
                className="trend-line-grid"
              />
              <text x={PAD_LEFT - 8} y={y + 4} className="trend-line-tick">
                {tick.toLocaleString()}
              </text>
            </g>
          );
        })}

        {areaPath && <path d={areaPath} className="trend-line-area" />}
        {linePath && <path d={linePath} className="trend-line-path" />}

        {points.map(([x], i) => (
          <text
            key={`x-${data[i].label}`}
            x={x}
            y={HEIGHT - 4}
            className="trend-line-tick trend-line-xtick"
          >
            {data[i].label}
          </text>
        ))}

        {hoverIndex !== null && (
          <line
            x1={points[hoverIndex][0]}
            x2={points[hoverIndex][0]}
            y1={PAD_TOP}
            y2={PAD_TOP + plotHeight}
            className="trend-line-crosshair"
          />
        )}

        {points.map(
          ([x, y], i) =>
            (i === hoverIndex || i === points.length - 1) && (
              <circle
                key={`dot-${data[i].label}`}
                cx={x}
                cy={y}
                r={5}
                className="trend-line-dot"
              />
            ),
        )}

        {last && points.length > 0 && (
          <text
            x={points[points.length - 1][0]}
            y={points[points.length - 1][1] - 12}
            textAnchor="end"
            className="trend-line-endlabel"
          >
            {last.value}
          </text>
        )}
      </svg>

      {hoverIndex !== null && (
        <div
          className="trend-line-tooltip"
          style={{
            left: `${(points[hoverIndex][0] / WIDTH) * 100}%`,
          }}
        >
          <strong>{data[hoverIndex].value}</strong> {seriesLabel} —{" "}
          {data[hoverIndex].label}
        </div>
      )}

      <table className="sr-only-table">
        <caption>{tableCaption}</caption>
        <thead>
          <tr>
            <th>{seriesLabel}</th>
            <th>{tableCaption}</th>
          </tr>
        </thead>
        <tbody>
          {data.map((d) => (
            <tr key={d.label}>
              <td>{d.label}</td>
              <td>{d.value}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export default TrendLine;
