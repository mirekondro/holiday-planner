import type { ProblemInfo } from '../../api/problems.ts'

/** Messages for one field, e.g. <FieldErrors problem={p} field="email" />. */
export function FieldErrors({ problem, field }: { problem: ProblemInfo | null; field: string }) {
  const messages = problem?.fields[field]
  if (!messages?.length) return null
  return (
    <ul className="field-errors" role="alert">
      {messages.map((message) => (
        <li key={message}>{message}</li>
      ))}
    </ul>
  )
}

/** The overall message plus any errors that do not belong to a field shown in the form. */
export function FormProblem({ problem, shownFields }: { problem: ProblemInfo | null; shownFields: string[] }) {
  if (!problem) return null
  const other = Object.entries(problem.fields)
    .filter(([field]) => !shownFields.includes(field))
    .flatMap(([, messages]) => messages)

  return (
    <div className="form-problem" role="alert">
      <p>{problem.title}</p>
      {other.length > 0 && (
        <ul>
          {other.map((message) => (
            <li key={message}>{message}</li>
          ))}
        </ul>
      )}
    </div>
  )
}
