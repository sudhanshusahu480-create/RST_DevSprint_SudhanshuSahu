import { useCallback, useEffect, useRef, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { Alert, Modal } from '../../components/ui/Controls'
import { useAuth } from '../../contexts/Auth'
import { errorMessage } from '../../services/api'
import type { AttemptView } from '../../types/student'
import { PortalState } from './PortalState'

export default function Workspace() {
  const id = Number(useParams().id)
  const { api } = useAuth()
  const [view, setView] = useState<AttemptView>()
  const [index, setIndex] = useState(0)
  const [remaining, setRemaining] = useState(0)
  const [failure, setFailure] = useState('')
  const [feedback, setFeedback] = useState('')
  const [confirm, setConfirm] = useState(false)
  const [busy, setBusy] = useState(false)
  const [monitorWarning, setMonitorWarning] = useState('')
  const locked = useRef(false)
  const pending = useRef<{ question: number; option: number | null } | null>(null)
  const end = useRef(0)
  const load = useCallback(async () => {
    if (locked.current) return
    locked.current = true
    try {
      const current = await api.attempt(id)
      const left = Math.max(0, Date.parse(current.deadlineAtUtc) - Date.parse(current.serverTimeUtc))
      end.current = performance.now() + left
      setRemaining(Math.ceil(left / 1000))
      setView(current)
      if (current.status !== 'In Progress') pending.current = null
      setFailure('')
    } catch (e) { setFailure(errorMessage(e)) }
    finally { locked.current = false }
  }, [api, id])
  useEffect(() => { void load() }, [load])
  const save = useCallback(async () => {
    const choice = pending.current
    if (!choice || locked.current) return
    locked.current = true
    setBusy(true)
    setFailure('')
    try {
      await api.answer(id, choice.question, choice.option)
      setView(previous => previous && ({ ...previous, questions: previous.questions.map(q =>
        q.id === choice.question ? { ...q, selectedOptionId: choice.option } : q) }))
      pending.current = null
      setFeedback('Answer saved.')
    } catch (e) { setFailure(errorMessage(e)); setFeedback('Answer pending. Retry to confirm it was saved.') }
    finally { locked.current = false; setBusy(false) }
  }, [api, id])
  useEffect(() => {
    const reconnect = () => { if (pending.current) void save(); else void load() }
    window.addEventListener('online', reconnect)
    window.addEventListener('focus', reconnect)
    return () => { window.removeEventListener('online', reconnect); window.removeEventListener('focus', reconnect) }
  }, [load, save])
  useEffect(() => {
    if (view?.status !== 'In Progress') return
    let lastCheck = performance.now()
    const timer = window.setInterval(() => {
      const left = Math.max(0, Math.ceil((end.current - performance.now()) / 1000))
      setRemaining(left)
      if ((left === 0 && performance.now() - lastCheck > 1000) || performance.now() - lastCheck > 30000) {
        lastCheck = performance.now()
        if (left > 0 && pending.current) void save()
        else void load()
      }
    }, 500)
    return () => clearInterval(timer)
  }, [view?.status, load, save])

  useEffect(() => {
    if (!view || view.status !== 'In Progress') return
    const report = (eventType: 'TabSwitch' | 'WindowBlur' | 'FullscreenExit' | 'Copy' | 'Paste' | 'ContextMenu', message: string) => {
      setMonitorWarning(message)
      void api.recordActivity(view.id, eventType).catch(() => {
        setMonitorWarning('Activity could not be recorded. Your examination timer and answers remain active.')
      })
    }
    const visibility = () => {
      if (document.hidden) report('TabSwitch', 'Tab switch detected.')
    }
    const blur = () => report('WindowBlur', 'Examination window lost focus.')
    const fullscreen = () => {
      if (!document.fullscreenElement) report('FullscreenExit', 'Fullscreen mode exited.')
    }
    const copy = () => report('Copy', 'Clipboard copy activity detected.')
    const paste = () => report('Paste', 'Clipboard paste activity detected.')
    const context = () => report('ContextMenu', 'Context menu activity detected.')
    document.addEventListener('visibilitychange', visibility)
    window.addEventListener('blur', blur)
    document.addEventListener('fullscreenchange', fullscreen)
    document.addEventListener('copy', copy)
    document.addEventListener('paste', paste)
    document.addEventListener('contextmenu', context)
    return () => {
      document.removeEventListener('visibilitychange', visibility)
      window.removeEventListener('blur', blur)
      document.removeEventListener('fullscreenchange', fullscreen)
      document.removeEventListener('copy', copy)
      document.removeEventListener('paste', paste)
      document.removeEventListener('contextmenu', context)
    }
  }, [api, view])

  async function enterFullscreen() {
    try {
      await document.documentElement.requestFullscreen()
      setMonitorWarning('')
    } catch {
      setMonitorWarning('Fullscreen is unavailable in this browser.')
    }
  }

  async function submit() {
    if (locked.current || pending.current) return
    locked.current = true
    setBusy(true)
    try { await api.submitAttempt(id); setConfirm(false) }
    catch (e) { setFailure(errorMessage(e)); setConfirm(false) }
    finally { locked.current = false; setBusy(false) }
    await load()
  }
  if (!view) return <PortalState error={failure} retry={() => void load()}/>
  if (view.status !== 'In Progress') return <section className="card exam-section"><h1>Examination submitted</h1>
    {view.publishedResultId ? <Link to={'/student/results/' + view.publishedResultId}>View published result</Link>
      : <p>Your examination has been submitted. Results are awaiting publication.</p>}
    <Link to="/student/exams">My Examinations</Link></section>
  const q = view.questions[index]
  if (!q) return <Alert>Question content is unavailable.</Alert>
  const answered = view.questions.filter(item => item.selectedOptionId !== null).length
  const disabled = busy || !!pending.current || remaining <= 0
  function select(option: number | null) {
    if (disabled || locked.current) return
    pending.current = { question: q.id, option }
    setFeedback('Saving…')
    void save()
  }
  return <section><div className="heading"><h1>{view.title}</h1>
    <p>Time remaining · {Math.floor(remaining / 3600)}h {Math.floor(remaining / 60) % 60}m {remaining % 60}s</p>
    <button type="button" onClick={() => void enterFullscreen()}>Enter fullscreen</button></div>
    {monitorWarning && <Alert>{monitorWarning}</Alert>}
    <div className="card exam-section"><p>{answered} of {view.questions.length} answered</p>
      <div className="question-nav">{view.questions.map((item, n) => <button key={item.id} disabled={disabled}
        aria-current={index === n ? 'step' : undefined} aria-label={'Question ' + (n + 1) + (item.selectedOptionId === null ? ', unanswered' : ', answered')}
        className={item.selectedOptionId === null ? '' : 'answered'} onClick={() => setIndex(n)}>{n + 1}</button>)}</div>
      <h2>Question {index + 1}</h2><fieldset disabled={disabled}><legend>{q.prompt}</legend>
        {q.options.map(o => <label className="student-option" key={o.id}><input type="radio" name={'question' + q.id}
          checked={(pending.current?.question === q.id ? pending.current.option : q.selectedOptionId) === o.id}
          onChange={() => select(o.id)}/>{o.text}</label>)}</fieldset>
      <button disabled={disabled || q.selectedOptionId === null} onClick={() => select(null)}>Clear answer</button>
      <p role="status">{feedback}</p>{failure && <Alert>{failure}</Alert>}
      {pending.current && !busy && <button onClick={() => void save()}>Retry save</button>}
      <div className="actions"><button disabled={disabled || index === 0} onClick={() => setIndex(index - 1)}>Previous</button>
        <button disabled={disabled || index === view.questions.length - 1} onClick={() => setIndex(index + 1)}>Next</button>
        <button className="primary" disabled={disabled} onClick={() => setConfirm(true)}>Submit examination</button></div>
    </div>
    {confirm && <Modal title="Submit examination" close={() => setConfirm(false)} busy={busy}>
      <p>{view.questions.length - answered} unanswered. Submission closes your attempt.</p><div className="actions">
        <button disabled={busy} onClick={() => setConfirm(false)}>Cancel</button>
        <button className="primary" disabled={busy} onClick={() => void submit()}>Confirm submission</button></div></Modal>}
  </section>
}
