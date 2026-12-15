import { useCallback, useEffect, useState } from 'react'
import { Alert } from '../../components/ui/Controls'
import { useAuth } from '../../contexts/Auth'
import { errorMessage } from '../../services/api'
import type { ExamPage } from '../../types/exams'
import type { ActivityPage } from '../../types/student'

export default function MonitoringPage() {
  const { api } = useAuth()
  const [exams, setExams] = useState<ExamPage>()
  const [examId, setExamId] = useState<number>()
  const [activity, setActivity] = useState<ActivityPage>()
  const [error, setError] = useState('')

  useEffect(() => {
    const controller = new AbortController()
    const query = new URLSearchParams({ page: '1', pageSize: '100' })
    void api.exams(query, controller.signal).then(page => {
      if (!controller.signal.aborted) setExams(page)
    }).catch(failure => {
      if (!controller.signal.aborted) setError(errorMessage(failure))
    })
    return () => controller.abort()
  }, [api])

  const loadActivity = useCallback((signal: AbortSignal) => {
    if (!examId) return Promise.resolve(undefined)
    const query = new URLSearchParams({ page: '1', pageSize: '100' })
    return api.examActivity(examId, query, signal)
  }, [api, examId])

  useEffect(() => {
    if (!examId) return
    const controller = new AbortController()
    setError('')
    void loadActivity(controller.signal).then(value => {
      if (value && !controller.signal.aborted) setActivity(value)
    }).catch(failure => {
      if (!controller.signal.aborted) setError(errorMessage(failure))
    })
    return () => controller.abort()
  }, [examId, loadActivity])

  return <section>
    <div className="heading"><h1>Monitoring</h1><p>Recorded browser events require human review.</p></div>
    {error && <Alert>{error}</Alert>}
    <div className="card exam-section">
      <label htmlFor="monitoring-exam">Examination</label>
      <select id="monitoring-exam" value={examId ?? ''} onChange={event => setExamId(Number(event.target.value) || undefined)}>
        <option value="">Select an examination</option>
        {exams?.items.map(exam => <option key={exam.id} value={exam.id}>{exam.title}</option>)}
      </select>
    </div>
    {!examId ? <div className="card empty">Select an authorized examination to review activity.</div> : activity && <>
      <div className="student-stats">
        <div className="card exam-section"><small>Tab switches</small><h2>{activity.summary.tabSwitches}</h2></div>
        <div className="card exam-section"><small>Focus losses</small><h2>{activity.summary.windowFocusLosses}</h2></div>
        <div className="card exam-section"><small>Fullscreen exits</small><h2>{activity.summary.fullscreenExits}</h2></div>
        <div className="card exam-section"><small>Copy</small><h2>{activity.summary.copyEvents}</h2></div>
        <div className="card exam-section"><small>Paste</small><h2>{activity.summary.pasteEvents}</h2></div>
        <div className="card exam-section"><small>Context menu</small><h2>{activity.summary.contextMenuEvents}</h2></div>
      </div>
      {activity.items.length === 0
        ? <div className="card empty">No browser activity has been recorded for this examination.</div>
        : <div className="card exam-section"><table><thead><tr><th>Student</th><th>Event</th><th>Recorded (UTC)</th><th>Attempt</th></tr></thead>
          <tbody>{activity.items.map(item => <tr key={item.id}><td>{item.studentName}</td><td>{item.eventType}</td><td>{new Date(item.recordedAtUtc).toLocaleString()}</td><td>{item.attemptStatus}</td></tr>)}</tbody></table></div>}
    </>}
  </section>
}
