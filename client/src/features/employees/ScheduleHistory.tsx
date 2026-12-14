import { useState, type FormEvent } from 'react'
import { api } from '../../api/client.ts'
import type { WorkSchedulePeriodDto } from '../../api/generated/Api.ts'
import { readProblem, type ProblemInfo } from '../../api/problems.ts'
import { formatDate } from './employee.ts'
import { FieldErrors, FormProblem } from './FormErrors.tsx'
import ScheduleEditor from './ScheduleEditor.tsx'
import { describeDay, fromScheduleDays, toScheduleDays, weekdayNames, weekProblems } from './schedule.ts'

/** The full schedule history, newest first. History is never edited – a change starts a new period. */
export function ScheduleHistoryTable({ periods }: { periods: WorkSchedulePeriodDto[] }) {
  if (periods.length === 0) return <p>No work schedule yet.</p>

  return (
    <table className="data-table">
      <thead>
        <tr>
          <th scope="col">Period</th>
          <th scope="col">Hours / week</th>
          {[1, 2, 3, 4, 5].map((weekday) => (
            <th key={weekday} scope="col">
              {weekdayNames[weekday].slice(0, 3)}
            </th>
          ))}
        </tr>
      </thead>
      <tbody>
        {[...periods].reverse().map((period) => (
          <tr key={period.id}>
            <td>
              {formatDate(period.validFrom)} – {period.validTo ? formatDate(period.validTo) : 'now'}
            </td>
            <td>{period.weeklyHours?.toFixed(2)}</td>
            {[1, 2, 3, 4, 5].map((weekday) => {
              const day = period.days?.find((d) => d.weekday === weekday)
              return <td key={weekday}>{day ? describeDay(day) : '–'}</td>
            })}
          </tr>
        ))}
      </tbody>
    </table>
  )
}

interface ChangeScheduleFormProps {
  employeeId: string
  current: WorkSchedulePeriodDto | undefined
  onSaved: (periods: WorkSchedulePeriodDto[]) => void
}

/** Accountant or system owner: start a new schedule period (e.g. full time → part time). */
export function ChangeScheduleForm({ employeeId, current, onSaved }: ChangeScheduleFormProps) {
  const [validFrom, setValidFrom] = useState('')
  const [week, setWeek] = useState(() => fromScheduleDays(current?.days))
  const [problem, setProblem] = useState<ProblemInfo | null>(null)
  const [saving, setSaving] = useState(false)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const weekErrors = weekProblems(week)
    if (weekErrors.length > 0) {
      setProblem({ status: null, title: 'Please fix the work schedule.', fields: { days: weekErrors } })
      return
    }

    setSaving(true)
    setProblem(null)
    try {
      onSaved(await api.api.employeesAddSchedule(employeeId, { validFrom: validFrom || null, days: toScheduleDays(week) }))
      setValidFrom('')
    } catch (error) {
      setProblem(readProblem(error))
    } finally {
      setSaving(false)
    }
  }

  return (
    <form className="form" onSubmit={handleSubmit} noValidate>
      <p>The current schedule ends the day before the new one starts. Earlier periods are never changed.</p>
      <label>
        New schedule starts
        <input type="date" value={validFrom} onChange={(e) => setValidFrom(e.target.value)} />
        <FieldErrors problem={problem} field="validfrom" />
      </label>
      <ScheduleEditor rows={week} onChange={setWeek} disabled={saving} />
      <FieldErrors problem={problem} field="days" />
      <FormProblem problem={problem} shownFields={['validfrom', 'days']} />
      <div>
        <button type="submit" className="button" disabled={saving}>
          {saving ? 'Saving…' : 'Start new schedule'}
        </button>
      </div>
    </form>
  )
}
