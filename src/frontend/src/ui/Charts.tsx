import { useId, type ReactNode } from 'react'
import type { Tone } from './Format'

// Charts drawn with SVG and CSS. They are hidden from screen readers, because the text beside each one gives every value.
// The parts keep the order of the totals next to them, so a hovered total can point out its part.
// A part without a value is still loading and draws nothing.
export interface Part { value?: number; tone: Tone }

const sum = (values: number[]) => values.reduce((total, value) => total + value, 0)
const valuesOf = (parts: Part[]) => parts.map(({ value = 0 }) => value)

// Every gauge runs over 270 degrees, from the lower left to the lower right.
const start = 135
const sweep = 270

// One line at a share of the scale, from the inner to the outer radius.
function scaleLine(center: number, share: number, inner: number, outer: number) {
  const angle = (start + share * sweep) * Math.PI / 180
  const point = (radius: number) => [Math.cos(angle), Math.sin(angle)].map(part => (center + radius * part).toFixed(1)).join(' ')
  return 'M' + point(inner) + 'L' + point(outer)
}

const divisions = Array.from({ length: 101 }, (_, index) => index)
const major = divisions.filter(index => index % 10 === 0).map(index => scaleLine(500, index / 100, 404, 470)).join('')
const minor = divisions.filter(index => index % 10).map(index => scaleLine(500, index / 100, index % 5 ? 446 : 430, 470)).join('')

// The gauge face of the sign-in panel. It is decoration and shows no reading.
export function EntryGauge() {
  return <svg className="entry-gauge" viewBox="0 0 1000 1000" aria-hidden="true" focusable="false">
    <circle className="gauge-face" cx="500" cy="500" r="498" />
    <circle className="gauge-ring" cx="500" cy="500" r="340" />
    <path className="gauge-minor" d={minor} />
    <path className="gauge-major" d={major} />
    <g className="gauge-needle"><path d="M500 500H54" /><circle cx="500" cy="500" r="26" /></g>
  </svg>
}

const mostMarks = 120

// One mark for each record. A larger total shares 120 marks, and a status in use always keeps one.
function countMarks(values: number[]) {
  const scale = Math.min(1, mostMarks / sum(values))
  return values.map(value => value && Math.max(1, Math.round(value * scale)))
}

// A gauge made of status marks. The needle stands where the marks of the first status end.
// Each later status has longer marks, so color is not the only difference.
export function Dial({ parts, unit, children }: { parts: Part[]; unit: string; children: ReactNode }) {
  const mask = useId()
  const values = valuesOf(parts)
  const counts = countMarks(values)
  const marks = sum(counts)
  const line = (index: number, inner: number) => scaleLine(200, (index + .5) / marks, inner, 192)
  return <div className="dial">
    <svg viewBox="0 0 400 400" aria-hidden="true" focusable="false">
      {/* User space, because the box around one straight mark has no width and would hide it. */}
      <mask id={mask} maskUnits="userSpaceOnUse"><circle cx="200" cy="200" r="172" pathLength="360" /></mask>
      <circle className="dial-face" cx="200" cy="200" r="138" />
      <g className="parts" strokeWidth={Math.min(9, 380 / Math.max(1, marks))} mask={'url(#' + mask + ')'}>
        {parts.map(({ tone }, part) => {
          const before = sum(counts.slice(0, part))
          return <path key={part} className={'line-' + tone}
            d={Array.from({ length: counts[part] }, (_, index) => line(before + index, 166 - part * 8)).join('')} />
        })}
      </g>
      <path className="dial-needle" d={scaleLine(200, 0, 134, 194)} style={{ rotate: (marks && counts[0] / marks) * sweep + 'deg' }} />
    </svg>
    <div className="chart-text">{children}</div>
    {marks > 0 && marks === sum(values) && <p className="dial-note" aria-hidden="true">One mark per {unit}</p>}
  </div>
}

// Shares of one total. A gap separates the parts, unless one part is the whole.
// A part below 2% is drawn as 2%, so it stays visible. The text beside the chart has the exact values.
export function Donut({ parts, children }: { parts: Part[]; children: ReactNode }) {
  const values = valuesOf(parts)
  const drawn = values.map(value => value && Math.max(value, sum(values) * .02))
  const gap = drawn.filter(Boolean).length > 1 ? 1.2 : 0
  const share = (amount: number) => amount && amount / sum(drawn) * 100
  return <div className="donut">
    <svg viewBox="0 0 100 100" aria-hidden="true" focusable="false">
      <circle className="donut-track" cx="50" cy="50" r="43" />
      <g className="parts">{parts.map(({ tone }, part) => <circle key={part} className={'line-' + tone} cx="50" cy="50" r="43" pathLength="100"
        strokeDasharray={(drawn[part] && share(drawn[part]) - gap) + ' 100'} strokeDashoffset={-share(sum(drawn.slice(0, part)))} />)}</g>
    </svg>
    <div className="chart-text">{children}</div>
  </div>
}

// Amounts of ordered stages on one baseline.
export function Columns({ parts, children }: { parts: Part[]; children: ReactNode }) {
  const values = valuesOf(parts)
  const most = Math.max(...values)
  return <div className="stages">
    <div className="parts" aria-hidden="true">
      {parts.map(({ tone }, part) => <i key={part} className={'mark-' + tone}
        style={{ height: values[part] && Math.max(4, values[part] / most * 100) + '%' }} />)}
    </div>
    <div className="chart-text">{children}</div>
  </div>
}

// A thin bar under a figure, as a share of the scale. The limit line marks a threshold.
export function Meter({ share, tone, limit }: { share: number; tone?: Tone; limit?: number }) {
  return <span className="meter" aria-hidden="true">
    <i className={tone && 'mark-' + tone} style={{ width: Math.max(0, Math.min(1, share)) * 100 + '%' }} />
    {limit && <b style={{ left: limit * 100 + '%' }} />}
  </span>
}
