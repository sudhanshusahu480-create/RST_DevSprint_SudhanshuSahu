import { useCallback, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { Alert } from '../../components/ui/Controls'
import { useAuth } from '../../contexts/Auth'
import { errorMessage } from '../../services/api'
import { formatSchedule } from '../exams/schedule'
import { PortalState } from './PortalState'
import { usePortalData } from './usePortalData'

export function Dashboard() {
  const { user, api } = useAuth()
  const { data, error, reload } = usePortalData(api.dashboard)
  return <section><div className="heading"><h1>Welcome, {user?.displayName}</h1><p>Your examination dashboard</p></div>
    {!data ? <PortalState error={error} retry={reload}/> : <>
      <div className="student-stats">{[
        ['Assigned exams', data.total], ['Available', data.available], ['Upcoming', data.upcoming],
        ['Completed', data.completed], ['Average published score', data.averageScore === null ? '—' : data.averageScore.toFixed(2) + '%'],
      ].map(([label, value]) => <div className="card exam-section" key={label}><small>{label}</small><h2>{value}</h2></div>)}</div>
      <section className="card exam-section"><h2>Recent activity</h2>
        {data.activity.length ? <ul>{data.activity.map(a => <li key={a.title + a.action + a.time}>{a.title} · {a.action} · {formatSchedule(a.time)}</li>)}</ul> : <p>Your examination activity will appear here after you start an exam.</p>}
        <Link to="/student/exams">My Examinations</Link>
      </section>
      <section className="card exam-section"><h2>Recent published results</h2>
        {data.recentResults.length ? data.recentResults.map(r => <Link to={'/student/results/' + r.id} key={r.id}>{r.examTitle} · {r.percentage}%</Link>) : <p>You have no published results yet.</p>}
      </section></>}
  </section>
}

export function MyExams() {
  const { api } = useAuth()
  const { data, error, reload } = usePortalData(api.studentExams)
  const [busy, setBusy] = useState<number>()
  const [failure, setFailure] = useState('')
  const navigate = useNavigate()
  async function start(id: number) {
    if (busy) return
    setBusy(id)
    setFailure('')
    try { await api.startAttempt(id); navigate('/student/exams/' + id) }
    catch (e) { setFailure(errorMessage(e)); reload() }
    finally { setBusy(undefined) }
  }
  return <section><div className="row heading"><h1>My Examinations</h1><button onClick={reload}>Refresh</button></div>
    {failure && <Alert>{failure}</Alert>}
    {!data ? <PortalState error={error} retry={reload}/> : !data.length ? <div className="card empty">You have no assigned published examinations yet.</div>
      : data.map(exam => <article className="card exam-section" key={exam.id}>
        <h2>{exam.title}</h2><p>{exam.subject} · {exam.status}</p>
        <p>{formatSchedule(exam.startsAtUtc)} – {formatSchedule(exam.endsAtUtc)} · {exam.durationMinutes ? exam.durationMinutes + ' minutes' : 'Until scheduled end'}</p>
        <small>{exam.questionCount} questions · {exam.totalMarks} marks · {exam.passingMarks} to pass</small>
        <details><summary>View instructions</summary><p>{exam.instructions || 'No additional instructions.'}</p></details>
        <details><summary>Browser monitoring notice</summary><p>This examination records tab switches, window focus loss, fullscreen exits, copy, paste and context-menu activity. These signals are not cheating proof and do not automatically change marks or submit the exam.</p></details>
        <div className="actions">
          {exam.status === 'Available' && <button className="primary" disabled={!!busy} onClick={() => void start(exam.id)}>Start examination</button>}
          {exam.status === 'In Progress' && <Link className="exam-link primary" to={'/student/exams/' + exam.id}>Resume examination</Link>}
          {exam.publishedResultId && <Link to={'/student/results/' + exam.publishedResultId}>View result</Link>}
        </div>
      </article>)}
  </section>
}

export function MyResults() {
  const { api } = useAuth()
  const load = useCallback((signal: AbortSignal) => {
    const query = new URLSearchParams({ page: '1', pageSize: '100' })
    return api.studentResults(query, signal)
  }, [api])
  const { data, error, reload } = usePortalData(load)
  return <section><div className="row heading"><h1>My Results</h1><button onClick={reload}>Refresh</button></div>
    {!data ? <PortalState error={error} retry={reload}/> : data.items.length === 0
      ? <div className="card empty">You have no published results yet.</div>
      : data.items.map(result => <article className="card exam-section" key={result.id}>
        <h2>{result.examTitle}</h2><p>{result.subject}</p>
        <div className="student-stats">
          <div><small>Marks</small><strong>{result.awardedMarks} / {result.totalMarks}</strong></div>
          <div><small>Percentage</small><strong>{result.percentage.toFixed(2)}%</strong></div>
          <div><small>Result</small><strong>{result.passed ? 'Pass' : 'Fail'}</strong></div>
        </div>
        <p>Exam date: {formatSchedule(result.examDate)} · Answered: {result.answered} · Unanswered: {result.unanswered}</p>
        <Link to={'/student/results/' + result.id}>View result</Link>
      </article>)}
  </section>
}

export function ResultDetail() {
  const id = Number(useParams().id)
  const { api } = useAuth()
  const load = useCallback((signal: AbortSignal) => api.studentResult(id, signal), [api, id])
  const { data, error, reload } = usePortalData(load)
  if (!data) return <PortalState error={error} retry={reload}/>
  return <section><div className="heading"><h1>{data.examTitle}</h1><p>{data.subject}</p></div>
    <div className="card exam-section">
      <div className="student-stats">
        <div><small>Obtained marks</small><strong>{data.awardedMarks}</strong></div>
        <div><small>Maximum marks</small><strong>{data.totalMarks}</strong></div>
        <div><small>Percentage</small><strong>{data.percentage.toFixed(2)}%</strong></div>
        <div><small>Outcome</small><strong>{data.passed ? 'Pass' : 'Fail'}</strong></div>
      </div>
      <p>Correct: {data.correct} · Incorrect: {data.incorrect} · Answered: {data.answered} · Unanswered: {data.unanswered}</p>
      <p>Exam date: {formatSchedule(data.examDate)} · Submission: {data.submissionReason}</p>
      <Link to="/student/results">Back to My Results</Link>
    </div>
  </section>
}
