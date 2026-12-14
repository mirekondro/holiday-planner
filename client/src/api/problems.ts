import { isHttpError } from './client.ts'

export interface ProblemInfo {
  status: number | null
  /** Main message to show (ProblemDetails.title or a fallback). */
  title: string
  /** Field errors from ValidationProblemDetails, keyed by lower-case field name ("email", "schedule", …). */
  fields: Record<string, string[]>
}

/** "$.employmentStart" / "EmploymentStart" / "request.Email" → "employmentstart" / "email". */
export function normalizeFieldKey(key: string): string {
  const last = key.replace(/^\$\./, '').split('.').pop() ?? key
  return last.toLowerCase()
}

/**
 * Turns what the generated client throws into something forms can show.
 * Pure except for the instanceof check, so it is unit tested with plain objects as well.
 */
export function readProblem(error: unknown, fallback = 'Something went wrong. Try again.'): ProblemInfo {
  if (!isHttpError(error)) return { status: null, title: 'Could not reach the server. Is the API running?', fields: {} }
  return problemFromBody(error.status, error.error, fallback)
}

export function problemFromBody(status: number, body: unknown, fallback: string): ProblemInfo {
  const problem = (body ?? {}) as { title?: string; errors?: Record<string, string[]> }
  const fields: Record<string, string[]> = {}
  for (const [key, messages] of Object.entries(problem.errors ?? {})) {
    const normalized = normalizeFieldKey(key)
    fields[normalized] = [...(fields[normalized] ?? []), ...messages]
  }

  const byStatus: Record<number, string> = {
    400: 'Please fix the highlighted fields.',
    401: 'Your session has expired. Log in again.',
    403: 'You are not allowed to do this.',
    404: 'Not found.',
    409: 'This conflicts with existing data.',
  }
  // ASP.NET's generic validation title is not helpful to users; prefer our own text for 400.
  const genericTitle = problem.title?.startsWith('One or more validation errors')
  const title = (!genericTitle && problem.title) || byStatus[status] || fallback

  return { status, title, fields }
}
