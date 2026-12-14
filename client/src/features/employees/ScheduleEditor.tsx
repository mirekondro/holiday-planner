import { rowHours, weekdayNames, weeklyHours, type WeekRow } from './schedule.ts'

interface ScheduleEditorProps {
  rows: WeekRow[]
  onChange: (rows: WeekRow[]) => void
  disabled?: boolean
}

/** Monday–Friday with From/To times. Unticking "Works" makes the day a day off. */
export default function ScheduleEditor({ rows, onChange, disabled }: ScheduleEditorProps) {
  const update = (weekday: number, change: Partial<WeekRow>) =>
    onChange(rows.map((row) => (row.weekday === weekday ? { ...row, ...change } : row)))

  return (
    <table className="data-table schedule-editor">
      <thead>
        <tr>
          <th scope="col">Day</th>
          <th scope="col">Works</th>
          <th scope="col">From</th>
          <th scope="col">To</th>
          <th scope="col">Hours</th>
        </tr>
      </thead>
      <tbody>
        {rows.map((row) => {
          const name = weekdayNames[row.weekday]
          return (
            <tr key={row.weekday}>
              <th scope="row">{name}</th>
              <td>
                <input
                  type="checkbox"
                  aria-label={`${name} is a working day`}
                  checked={row.working}
                  disabled={disabled}
                  onChange={(e) => update(row.weekday, { working: e.target.checked })}
                />
              </td>
              <td>
                <input
                  type="time"
                  aria-label={`${name} from`}
                  value={row.start}
                  disabled={disabled || !row.working}
                  onChange={(e) => update(row.weekday, { start: e.target.value })}
                />
              </td>
              <td>
                <input
                  type="time"
                  aria-label={`${name} to`}
                  value={row.end}
                  disabled={disabled || !row.working}
                  onChange={(e) => update(row.weekday, { end: e.target.value })}
                />
              </td>
              <td>{row.working ? rowHours(row).toFixed(2) : 'Day off'}</td>
            </tr>
          )
        })}
      </tbody>
      <tfoot>
        <tr>
          <th scope="row" colSpan={4}>
            Per week
          </th>
          <td>
            <strong>{weeklyHours(rows).toFixed(2)} h</strong>
          </td>
        </tr>
      </tfoot>
    </table>
  )
}
