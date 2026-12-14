import { useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../api/client.ts'
import type { RequestForApprovalDto } from '../../api/generated/Api.ts'
import { readProblem, type ProblemInfo } from '../../api/problems.ts'
import { paths } from '../../paths.ts'
import { formatDate } from '../employees/employee.ts'
import { FormProblem } from '../employees/FormErrors.tsx'
import { accountLabel, describeError, earningYearLabel, formatHours } from '../holiday/holiday.ts'
import { remainingAfter, typeLabel } from './approvals.ts'

interface Props {
  item: RequestForApprovalDto
  onDecided: (message: string) => void
}

export default function ApprovalCard({ item, onDecided }: Props) {
  const request = item.request ?? {}
  const name = item.employeeName || 'Unknown employee'
  const remaining = remainingAfter(item)

  const [comment, setComment] = useState('')
  const [busy, setBusy] = useState(false)
  const [problem, setProblem] = useState<ProblemInfo | null>(null)

  async function decide(approve: boolean) {
    if (!request.id) return
    setBusy(true)
    setProblem(null)
    try {
      const body = { comment: comment.trim() || null }
      if (approve) await api.api.approvalsApprove(request.id, body)
      else await api.api.approvalsDecline(request.id, body)
      onDecided(`${approve ? 'Approved' : 'Declined'}: ${name}, ${formatDate(request.from)} – ${formatDate(request.to)}.`)
    } catch (error) {
      setProblem(readProblem(error))
    } finally {
      setBusy(false)
    }
  }

  const requestErrors = problem?.fields.request ?? []

  return (
    <article className="card approval">
      <header className="approval-head">
        <h2>
          <Link to={paths.employee(request.employeeId ?? '')}>{name}</Link>
        </h2>
        {request.type && <span className="badge">{typeLabel[request.type]}</span>}
        {request.isMainHoliday && <span className="badge">Main holiday</span>}
      </header>

      <dl className="facts">
        <dt>Dates</dt>
        <dd>
          {request.type === 'Transfer'
            ? `Transfer from ${earningYearLabel(request.account, request.earningYear)} to the next year`
            : `${formatDate(request.from)} – ${formatDate(request.to)}`}
        </dd>
        <dt>Account</dt>
        <dd>{request.account ? accountLabel[request.account] : ''}</dd>
        <dt>{request.type === 'Cancellation' ? 'Hours returned' : request.type === 'Transfer' ? 'Hours moved' : 'Cost'}</dt>
        <dd>{formatHours(request.hours)}</dd>
        <dt>Available now</dt>
        <dd>{formatHours(item.availableHours)}</dd>
        <dt>Left after approval</dt>
        <dd className={remaining < 0 ? 'negative' : undefined}>
          {formatHours(remaining)}
          {remaining < 0 && ' (holiday debt)'}
        </dd>
        <dt>Requested on</dt>
        <dd>{formatDate(request.createdAt?.slice(0, 10))}</dd>
      </dl>

      <form className="form approval-form" onSubmit={(e) => e.preventDefault()} noValidate>
        <label>
          Comment for the employee (optional)
          <textarea rows={2} maxLength={500} value={comment} onChange={(e) => setComment(e.target.value)} />
        </label>

        <FormProblem problem={problem} shownFields={['request']} />
        {requestErrors.length > 0 && (
          <ul className="field-errors" role="alert">
            {requestErrors.map((code) => (
              <li key={code}>{describeError(code)}</li>
            ))}
          </ul>
        )}

        <div className="form-buttons">
          <button type="button" className="button" onClick={() => decide(true)} disabled={busy}>
            Approve
          </button>
          <button type="button" className="button secondary" onClick={() => decide(false)} disabled={busy}>
            Decline
          </button>
        </div>
      </form>
    </article>
  )
}
