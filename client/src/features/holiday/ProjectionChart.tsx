import type { BalancePointDto } from '../../api/generated/Api.ts'
import { formatHours } from './holiday.ts'

const monthFormat = new Intl.DateTimeFormat('en-GB', { month: 'short', year: '2-digit' })

function monthLabel(isoDate: string | undefined): string {
    if (!isoDate) return ''
    const [year, month, day] = isoDate.split('-').map(Number)
    return monthFormat.format(new Date(year, month - 1, day))
}

const width = 640
const height = 200
const axis = 24

export default function ProjectionChart({ points }: { points: BalancePointDto[] }) {
    if (points.length === 0) return null

    const max = Math.max(1, ...points.map((p) => Math.max(p.weeks1to5 ?? 0, p.week6 ?? 0)))
    const group = width / points.length
    const bar = Math.min(16, group / 3)
    const scale = (hours: number | undefined) => (Math.max(0, hours ?? 0) / max) * (height - axis - 8)

    return (
        <figure className="projection">
            <svg viewBox={`0 0 ${width} ${height}`} role="img" aria-label="Expected holiday balance for the next months">
                {points.map((point, index) => {
                    const x = index * group + group / 2
                    const label = index === 0 ? 'Today' : monthLabel(point.date)
                    const weeks = scale(point.weeks1to5)
                    const week6 = scale(point.week6)
                    return (
                        <g key={point.date}>
                            <rect className="bar weeks" x={x - bar - 1} y={height - axis - weeks} width={bar} height={weeks}>
                                <title>{`${label}: weeks 1–5 ${formatHours(point.weeks1to5)}`}</title>
                            </rect>
                            <rect className="bar week6" x={x + 1} y={height - axis - week6} width={bar} height={week6}>
                                <title>{`${label}: 6th week ${formatHours(point.week6)}`}</title>
                            </rect>
                            <text x={x} y={height - 6} textAnchor="middle">
                                {label}
                            </text>
                        </g>
                    )
                })}
            </svg>
            <figcaption className="legend">
        <span>
          <span className="legend-swatch weeks" /> Weeks 1–5
        </span>
                <span>
          <span className="legend-swatch week6" /> 6th week
        </span>
            </figcaption>
        </figure>
    )
}