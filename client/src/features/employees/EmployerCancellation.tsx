import { useEffect, useState, type FormEvent } from 'react'
import { api } from '../../api/client.ts'
import type { CancellableHolidayDto, EmployerCancellationDto } from '../../api/generated/Api.ts'
import { readProblem, type ProblemInfo } from '../../api/problems.ts'
import { formatDate } from './employee.ts'
import { FieldErrors, FormProblem } from './FormErrors.tsx'

const accountLabel = (account: string | undefined) => (account === 'Week6' ? '6th week' : 'Weeks 1–5')
const period = (from?: string, to?: string) => `${formatDate(from)} – ${formatDate(to)}`

/**
 * Accountant: take back approved holiday that has not started yet. The rules (only before it starts,
 * reason required, 6th week only in force-majeure-like situations) are checked again by the API.
 */
export default function EmployerCancellation({ employeeId }: { employeeId: string }) {
  const [cancellable, setCancellable] = useState<CancellableHolidayDto[] | null>(null)
  const [history, setHistory] = useState<EmployerCancellationDto[]>([])
  const [selected, setSelected] = useState<CancellableHolidayDto | null>(null)
  const [reload, setReload] = useState(0)
  const [message, setMessage] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    Promise.all([
      api.api.employerCancellationsCancellable({ employeeId }),
      api.api.employerCancellationsList({ employeeId }),
    ])
      .then(([list, done]) => {
        if (cancelled) return
        setCancellable(list)
        setHistory(done)
      })
      .catch(() => !cancelled && setCancellable([]))
    return () => {
      cancelled = true
    }
  }, [employeeId, reload])

  return (
    <>
      <p>
        Only holiday that has not started can be cancelled. The employer covers the employee&apos;s documented
        financial loss; the hours go back to the employee&apos;s balance.
      </p>
      {message && <p className="success">{message}</p>}

      {cancellable === null && <p>Loading…</p>}
      {cancellable?.length === 0 && <p>No approved upcoming holiday.</p>}
      {cancellable && cancellable.length > 0 && (
        <table className="data-table">
          <thead>
            <tr>
              <th scope="col">Period</th>
              <th scope="col">Account</th>
              <th scope="col">Hours</th>
              <th scope="col">
                <span className="visually-hidden">Actions</span>
              </th>
            </tr>
          </thead>
          <tbody>
            {cancellable.map((holiday) => (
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
                    Cancel holiday…
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      {selected && (
        <CancelForm
          key={selected.holidayRequestId}
          holiday={selected}
          onClose={() => setSelected(null)}
          onCancelled={(done) => {
            setSelected(null)
            setMessage(`Cancelled ${period(done.from, done.to)} – ${done.returnedHours?.toFixed(2)} h returned.`)
            setReload((n) => n + 1)
          }}
        />
      )}

      {history.length > 0 && (
        <>
          <h3>Cancelled by the employer</h3>
          <table className="data-table">
            <thead>
              <tr>
                <th scope="col">Period</th>
                <th scope="col">Returned</th>
                <th scope="col">Reason</th>
                <th scope="col">Employee&apos;s loss</th>
                <th scope="col">Cancelled</th>
              </tr>
            </thead>
            <tbody>
              {history.map((c) => (
                <tr key={c.cancellationId}>
                  <td>
                    {period(c.from, c.to)} ({accountLabel(c.account)})
                  </td>
                  <td>{c.returnedHours?.toFixed(2)} h</td>
                  <td>{c.reason}</td>
                  <td>{c.lossNote ?? '–'}</td>
                  <td>{formatDate(c.cancelledAt?.slice(0, 10))}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </>
      )}
    </>
  )
}

interface CancelFormProps {
  holiday: CancellableHolidayDto
  onClose: () => void
  onCancelled: (cancellation: EmployerCancellationDto) => void
}

function CancelForm({ holiday, onClose, onCancelled }: CancelFormProps) {
  const [reason, setReason] = useState('')
  const [lossNote, setLossNote] = useState('')
  const [forceMajeure, setForceMajeure] = useState(false)
  const [problem, setProblem] = useState<ProblemInfo | null>(null)
  const [saving, setSaving] = useState(false)
  const isWeek6 = holiday.account === 'Week6'

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSaving(true)
    setProblem(null)
    try {
      onCancelled(
        await api.api.employerCancellationsCreate({
          holidayRequestId: holiday.holidayRequestId,
          reason,
          lossNote: lossNote || null,
          forceMajeure,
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
        Cancel {period(holiday.from, holiday.to)} ({accountLabel(holiday.account)})
      </h3>
      <label>
        Reason (shown to the employee)
        <textarea rows={3} value={reason} maxLength={500} onChange={(e) => setReason(e.target.value)} />
        <FieldErrors problem={problem} field="reason" />
      </label>
      <label>
        Employee&apos;s financial loss the employer covers (optional)
        <input
          value={lossNote}
          maxLength={500}
          placeholder="e.g. Booked flight and hotel"
          onChange={(e) => setLossNote(e.target.value)}
        />
      </label>
      {isWeek6 && (
        <label className="inline-check">
          <input type="checkbox" checked={forceMajeure} onChange={(e) => setForceMajeure(e.target.checked)} />
          This is a force-majeure-like situation (required for a 6th-week holiday)
        </label>
      )}
      <FieldErrors problem={problem} field="forcemajeure" />
      <FormProblem problem={problem} shownFields={['reason', 'forcemajeure']} />
      <div className="form-buttons">
        <button type="submit" className="button" disabled={saving}>
          {saving ? 'Cancelling…' : 'Cancel holiday'}
        </button>
        <button type="button" className="button secondary" onClick={onClose} disabled={saving}>
          Keep it
        </button>
      </div>
    </form>
  )
}
