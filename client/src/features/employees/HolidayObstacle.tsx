import { useEffect, useState, type FormEvent } from 'react'
import { api } from '../../api/client.ts'
import type { HolidayObstacleDto, ObstacleHolidayDto } from '../../api/generated/Api.ts'
import { readProblem, type ProblemInfo } from '../../api/problems.ts'
import { formatDate, todayIso } from './employee.ts'
import { FieldErrors, FormProblem } from './FormErrors.tsx'
import { kindLabel, obstacleHint, obstacleKind } from './obstacle.ts'

const accountLabel = (account: string | undefined) => (account === 'Week6' ? '6th week' : 'Weeks 1–5')
const period = (from?: string, to?: string) => (from === to ? formatDate(from) : `${formatDate(from)} – ${formatDate(to)}`)

/**
 * Accountant: register illness before or during approved holiday (holiday obstacle). The replaced days go back to the
 * employee's balance. Waiting days, documentation and the 6th-week rule are checked by the API.
 */
export default function HolidayObstacle({ employeeId }: { employeeId: string }) {
  const [eligible, setEligible] = useState<ObstacleHolidayDto[] | null>(null)
  const [history, setHistory] = useState<HolidayObstacleDto[]>([])
  const [selected, setSelected] = useState<ObstacleHolidayDto | null>(null)
  const [reload, setReload] = useState(0)
  const [message, setMessage] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    Promise.all([api.api.holidayObstaclesEligible({ employeeId }), api.api.holidayObstaclesList({ employeeId })])
      .then(([list, done]) => {
        if (cancelled) return
        setEligible(list)
        setHistory(done)
      })
      .catch(() => !cancelled && setEligible([]))
    return () => {
      cancelled = true
    }
  }, [employeeId, reload])

  return (
    <>
      <p>
        If the employee is ill when the holiday should start, or falls ill during it, the sick holiday days can be
        given back so the holiday is taken later.
      </p>
      {message && <p className="success">{message}</p>}

      {eligible === null && <p>Loading…</p>}
      {eligible?.length === 0 && <p>No approved holiday that has started in the last 6 months.</p>}
      {eligible && eligible.length > 0 && (
        <table className="data-table">
          <thead>
            <tr>
              <th scope="col">Holiday</th>
              <th scope="col">Account</th>
              <th scope="col">Hours</th>
              <th scope="col">
                <span className="visually-hidden">Actions</span>
              </th>
            </tr>
          </thead>
          <tbody>
            {eligible.map((holiday) => (
              <tr key={holiday.holidayRequestId}>
                <td>
                  {period(holiday.from, holiday.to)}
                  {holiday.isMainHoliday && <span className="badge">Main holiday</span>}
                </td>
                <td>{accountLabel(holiday.account)}</td>
                <td>{holiday.hours?.toFixed(2)}</td>
                <td>
                  <button
                    type="button"
                    className="button secondary"
                    onClick={() => {
                      setMessage(null)
                      setSelected(holiday)
                    }}
                  >
                    Register illness…
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      {selected && (
        <ObstacleForm
          key={selected.holidayRequestId}
          holiday={selected}
          onClose={() => setSelected(null)}
          onSaved={(saved) => {
            setSelected(null)
            setMessage(
              `Illness ${period(saved.sickFrom, saved.sickTo)} registered – ${saved.returnedHours?.toFixed(2)} h returned` +
                (saved.waitingDays ? `, ${saved.waitingDays} waiting day(s) not replaced.` : '.'),
            )
            setReload((n) => n + 1)
          }}
        />
      )}

      {history.length > 0 && (
        <>
          <h3>Registered illness</h3>
          <table className="data-table">
            <thead>
              <tr>
                <th scope="col">Sick</th>
                <th scope="col">Holiday</th>
                <th scope="col">When</th>
                <th scope="col">Waiting days</th>
                <th scope="col">Returned</th>
                <th scope="col">Note</th>
              </tr>
            </thead>
            <tbody>
              {history.map((o) => (
                <tr key={o.id}>
                  <td>{period(o.sickFrom, o.sickTo)}</td>
                  <td>
                    {period(o.holidayFrom, o.holidayTo)} ({accountLabel(o.account)})
                  </td>
                  <td>{kindLabel(o.kind)}</td>
                  <td>{o.waitingDays}</td>
                  <td>{o.returnedHours?.toFixed(2)} h</td>
                  <td>{o.note ?? '–'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </>
      )}
    </>
  )
}

interface ObstacleFormProps {
  holiday: ObstacleHolidayDto
  onClose: () => void
  onSaved: (obstacle: HolidayObstacleDto) => void
}

function ObstacleForm({ holiday, onClose, onSaved }: ObstacleFormProps) {
  const holidayFrom = holiday.from ?? ''
  const holidayTo = holiday.to ?? ''
  const today = todayIso()
  const [sickFrom, setSickFrom] = useState(holidayFrom)
  const [sickTo, setSickTo] = useState(holidayTo < today ? holidayTo : today)
  const [documentation, setDocumentation] = useState(false)
  const [week6SpecialCase, setWeek6SpecialCase] = useState(false)
  const [note, setNote] = useState('')
  const [problem, setProblem] = useState<ProblemInfo | null>(null)
  const [saving, setSaving] = useState(false)

  const isWeek6 = holiday.account === 'Week6'
  const kind = obstacleKind(holidayFrom, sickFrom)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSaving(true)
    setProblem(null)
    try {
      onSaved(
        await api.api.holidayObstaclesCreate({
          holidayRequestId: holiday.holidayRequestId ?? null,
          sickFrom: sickFrom || null,
          sickTo: sickTo || null,
          documentationReceived: documentation,
          week6SpecialCase,
          note: note || null,
        }),
      )
    } catch (error) {
      setProblem(readProblem(error))
    } finally {
      setSaving(false)
    }
  }

  return (
    <form className="form cancel-form" onSubmit={handleSubmit} noValidate>
      <h3>
        Illness during {period(holidayFrom, holidayTo)} ({accountLabel(holiday.account)})
      </h3>
      <div className="date-pair">
        <label>
          First sick day
          <input type="date" value={sickFrom} max={today} onChange={(e) => setSickFrom(e.target.value)} />
          <FieldErrors problem={problem} field="sickfrom" />
        </label>
        <label>
          Last sick day
          <input type="date" value={sickTo} min={sickFrom} onChange={(e) => setSickTo(e.target.value)} />
          <FieldErrors problem={problem} field="sickto" />
        </label>
      </div>
      <p className="hint">
        {obstacleHint(kind, holiday.account)}
      </p>
      <label className="inline-check">
        <input type="checkbox" checked={documentation} onChange={(e) => setDocumentation(e.target.checked)} />
        Medical documentation received {kind === 'IllDuring' ? '(required)' : '(optional)'}
      </label>
      <FieldErrors problem={problem} field="documentationreceived" />
      {isWeek6 && (
        <label className="inline-check">
          <input
            type="checkbox"
            checked={week6SpecialCase}
            onChange={(e) => setWeek6SpecialCase(e.target.checked)}
          />
          This is a special case that allows suspending the 6th week
        </label>
      )}
      <FieldErrors problem={problem} field="week6specialcase" />
      <label>
        Note (optional)
        <input
          value={note}
          maxLength={500}
          placeholder="e.g. Doctor's note received 4 March"
          onChange={(e) => setNote(e.target.value)}
        />
      </label>
      <FormProblem
        problem={problem}
        shownFields={['sickfrom', 'sickto', 'documentationreceived', 'week6specialcase']}
      />
      <div className="form-buttons">
        <button type="submit" className="button" disabled={saving}>
          {saving ? 'Saving…' : 'Register illness'}
        </button>
        <button type="button" className="button secondary" onClick={onClose} disabled={saving}>
          Close
        </button>
      </div>
    </form>
  )
}
