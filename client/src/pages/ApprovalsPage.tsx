import { useEffect, useState } from 'react'
import { api } from '../api/client.ts'
import type { RequestForApprovalDto } from '../api/generated/Api.ts'
import { readProblem, type ProblemInfo } from '../api/problems.ts'
import ApprovalCard from '../features/approvals/ApprovalCard.tsx'
import { FormProblem } from '../features/employees/FormErrors.tsx'
import '../features/employees/employees.css'
import '../features/approvals/approvals.css'

export default function ApprovalsPage() {
  const [items, setItems] = useState<RequestForApprovalDto[] | null>(null)
  const [problem, setProblem] = useState<ProblemInfo | null>(null)
  const [message, setMessage] = useState<string | null>(null)
  const [reload, setReload] = useState(0)

  useEffect(() => {
    let cancelled = false
    api.api
      .approvalsPending()
      .then((list) => !cancelled && setItems(list))
      .catch((error: unknown) => !cancelled && setProblem(readProblem(error)))
    return () => {
      cancelled = true
    }
  }, [reload])

  function decided(text: string) {
    setMessage(text)
    setReload((n) => n + 1)
  }

  return (
    <section>
      <h1>Approvals</h1>
      <p>Requests waiting for a decision, oldest first. The balance is checked again when you approve.</p>

      {message && <p className="success">{message}</p>}
      <FormProblem problem={problem} shownFields={[]} />

      {items === null && !problem && <p>Loading…</p>}
      {items?.length === 0 && <p>No requests are waiting for approval.</p>}
      {items?.map((item) => (
        <ApprovalCard key={item.request?.id} item={item} onDecided={decided} />
      ))}
    </section>
  )
}
