import { useEffect, useState, type FormEvent } from 'react'
import { api } from '../../api/client.ts'
import type { RuleDto, RuleKey } from '../../api/generated/Api.ts'
import { readProblem, type ProblemInfo } from '../../api/problems.ts'
import { formatDate, todayIso } from '../employees/employee.ts'
import { FormProblem } from '../employees/FormErrors.tsx'
import {
  changeInEffect,
  firstOfNextMonth,
  formatRuleValue,
  plannedChanges,
  ruleErrorText,
  ruleInfo,
  validateRuleValue,
} from './rules.ts'
import '../employees/employees.css'

/**
 * System owner: holiday rule parameters (issue #23). A value never changes in place – a new value is added with a
 * future start date, so holiday already earned or approved keeps the rules it was made under.
 */
export default function RulesAdmin() {
  const [rules, setRules] = useState<RuleDto[] | null>(null)
  const [editing, setEditing] = useState<RuleKey | null>(null)
  const [problem, setProblem] = useState<ProblemInfo | null>(null)
  const [message, setMessage] = useState<string | null>(null)
  const [reload, setReload] = useState(0)
  const today = todayIso()

  useEffect(() => {
    let cancelled = false
    api.api
      .rulesGetAll()
      .then((list) => !cancelled && setRules(list))
      .catch((error: unknown) => !cancelled && setProblem(readProblem(error)))
    return () => {
      cancelled = true
    }
  }, [reload])

  async function remove(key: RuleKey, id: string | undefined, validFrom: string | undefined) {
    setProblem(null)
    setMessage(null)
    try {
      await api.api.rulesRemove(id ?? '')
      setMessage(`Removed the planned change of “${ruleInfo[key].label}” from ${formatDate(validFrom)}.`)
      setReload((n) => n + 1)
    } catch (error) {
      setProblem(readProblem(error))
    }
  }

  return (
    <>
      <p>
        Changes never rewrite the past: a new value starts on a future date, and everything before that keeps the old
        value.
      </p>
      {message && <p className="success">{message}</p>}
      <FormProblem problem={problem} shownFields={[]} />

      {rules === null && !problem && <p>Loading…</p>}
      {rules && (
        <table className="data-table rules-table">
          <thead>
            <tr>
              <th scope="col">Rule</th>
              <th scope="col">Value now</th>
              <th scope="col">In effect since</th>
              <th scope="col">Planned changes</th>
              <th scope="col">
                <span className="visually-hidden">Actions</span>
              </th>
            </tr>
          </thead>
          <tbody>
            {rules.map((rule) => {
              if (!rule.key) return null
              const key = rule.key
              const info = ruleInfo[key]
              const current = changeInEffect(rule.changes, today)
              const planned = plannedChanges(rule.changes, today)
              return (
                <tr key={key}>
                  <td>
                    <strong>{info.label}</strong>
                    <div className="muted">{info.description}</div>
                  </td>
                  <td>{formatRuleValue(key, rule.currentValue)}</td>
                  <td>
                    {current ? (
                      formatDate(current.validFrom)
                    ) : (
                      <span className="muted">Default</span>
                    )}
                  </td>
                  <td>
                    {planned.length === 0 && <span className="muted">–</span>}
                    <ul className="planned-list">
                      {planned.map((change) => (
                        <li key={change.id}>
                          {formatRuleValue(key, change.value)} from {formatDate(change.validFrom)}{' '}
                          <button
                            type="button"
                            className="link-button"
                            aria-label={`Remove ${info.label} ${formatRuleValue(key, change.value)} from ${formatDate(change.validFrom)}`}
                            onClick={() => void remove(key, change.id, change.validFrom)}
                          >
                            Remove
                          </button>
                        </li>
                      ))}
                    </ul>
                  </td>
                  <td>
                    <button
                      type="button"
                      className="button secondary"
                      onClick={() => {
                        setMessage(null)
                        setEditing(key)
                      }}
                    >
                      Change…
                    </button>
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      )}

      {editing && rules && (
        <RuleForm
          key={editing}
          rule={rules.find((r) => r.key === editing)}
          ruleKey={editing}
          today={today}
          onClose={() => setEditing(null)}
          onSaved={(text) => {
            setEditing(null)
            setMessage(text)
            setReload((n) => n + 1)
          }}
        />
      )}
    </>
  )
}

interface RuleFormProps {
  rule: RuleDto | undefined
  ruleKey: RuleKey
  today: string
  onClose: () => void
  onSaved: (message: string) => void
}

function RuleForm({ rule, ruleKey, today, onClose, onSaved }: RuleFormProps) {
  const info = ruleInfo[ruleKey]
  const [value, setValue] = useState(String(rule?.currentValue ?? rule?.defaultValue ?? ''))
  const [validFrom, setValidFrom] = useState(firstOfNextMonth(today))
  const [errors, setErrors] = useState<string[]>([])
  const [problem, setProblem] = useState<ProblemInfo | null>(null)
  const [saving, setSaving] = useState(false)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const found = validateRuleValue(ruleKey, value, validFrom, today)
    setErrors(found)
    setProblem(null)
    if (found.length > 0) return

    setSaving(true)
    try {
      await api.api.rulesAdd({ key: ruleKey, value: Number(value), validFrom })
      onSaved(`${info.label} will be ${formatRuleValue(ruleKey, Number(value))} from ${formatDate(validFrom)}.`)
    } catch (error) {
      const read = readProblem(error)
      setErrors(Object.values(read.fields).flat().map(ruleErrorText))
      setProblem(read)
    } finally {
      setSaving(false)
    }
  }

  return (
    <form className="form cancel-form" onSubmit={handleSubmit} noValidate>
      <h3>Change: {info.label}</h3>
      <p className="muted">{info.description}</p>
      <div className="date-pair">
        <label>
          New value {info.unit === 'month' ? '(month number 1–12)' : `(${info.unit})`}
          <input
            type="number"
            inputMode="decimal"
            min={info.min}
            max={info.max}
            step={info.whole ? 1 : 0.5}
            value={value}
            onChange={(e) => setValue(e.target.value)}
          />
        </label>
        <label>
          Starts on
          <input type="date" value={validFrom} onChange={(e) => setValidFrom(e.target.value)} />
        </label>
      </div>
      {errors.length > 0 && (
        <ul className="field-errors" role="alert">
          {errors.map((error) => (
            <li key={error}>{error}</li>
          ))}
        </ul>
      )}
      {problem && problem.status !== 400 && <FormProblem problem={problem} shownFields={[]} />}
      <div className="form-buttons">
        <button type="submit" className="button" disabled={saving}>
          {saving ? 'Saving…' : 'Plan change'}
        </button>
        <button type="button" className="button secondary" onClick={onClose} disabled={saving}>
          Close
        </button>
      </div>
    </form>
  )
}
