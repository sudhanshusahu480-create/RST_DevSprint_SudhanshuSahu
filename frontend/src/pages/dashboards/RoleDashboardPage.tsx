import { useCallback } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from '../../contexts/Auth'
import { formatSchedule } from '../exams/schedule'
import { PortalState } from '../student/PortalState'
import { usePortalData as useRolePortalData } from '../student/usePortalData'

export default function RoleDashboardPage({ role }: { role: 'Administrator' | 'Examiner' }) {
  const { api } = useAuth()
  const load = useCallback((signal: AbortSignal) =>
    role === 'Administrator' ? api.administratorDashboard(signal) : api.examinerDashboard(signal),
  [api, role])
  const { data, error, reload } = useRolePortalData(load)

  if (!data) return <section><div className="heading"><h1>{role} dashboard</h1></div>
    <PortalState error={error} retry={reload}/></section>

  const metrics = role === 'Administrator'
    ? [
      ['Students', data.totalStudents], ['Examiners', data.totalExaminers],
      ['Subjects', data.totalSubjects], ['Examinations', data.totalExaminations],
      ['Participation', data.participation], ['Monitoring events', data.monitoringEvents],
    ] : [
      ['Assigned subjects', data.assignedSubjects], ['Authorized students', data.assignedStudents],
      ['Owned examinations', data.totalExaminations], ['Participation', data.participation],
      ['Pending publications', data.unpublishedResults], ['Monitoring events', data.monitoringEvents],
    ]

  return <section>
    <div className="heading"><h1>{role} dashboard</h1><p>Current server-recorded overview</p></div>
    <div className="student-stats">
      {metrics.map(([label, value]) => <div className="card exam-section" key={label}>
        <small>{label}</small><h2>{value}</h2>
      </div>)}
    </div>

    <div className="dashboard-grid">
      <section className="card exam-section">
        <h2>Examination lifecycle</h2>
        <div className="lifecycle-list">
          {[['Upcoming', data.upcomingExaminations], ['Active', data.activeExaminations], ['Completed', data.completedExaminations]]
            .map(([label, value]) => <div key={label}><span>{label}</span><strong>{value}</strong></div>)}
        </div>
      </section>
      <section className="card exam-section">
        <h2>Attempts and results</h2>
        <p>Submitted attempts: <strong>{data.submittedAttempts}</strong></p>
        <p>Pending attempts: <strong>{data.pendingAttempts}</strong></p>
        <p>Published results: <strong>{data.publishedResults}</strong></p>
        <p>Unpublished results: <strong>{data.unpublishedResults}</strong></p>
        <p>Pass / Fail: <strong>{data.passedResults}</strong> / <strong>{data.failedResults}</strong></p>
      </section>
    </div>

    <div className="dashboard-grid">
      <section className="card exam-section">
        <h2>Recent examinations</h2>
        {data.recentExaminations.length === 0
          ? <p>No examinations are available.</p>
          : data.recentExaminations.map(exam => <Link className="dashboard-record" to={`/exams/${exam.id}`} key={exam.id}>
            <strong>{exam.title}</strong><small>{exam.subject} · {exam.status}</small>
            <span>{formatSchedule(exam.startsAtUtc)} · {exam.submittedAttempts}/{exam.assignments} submitted</span>
          </Link>)}
      </section>
      <section className="card exam-section">
        <h2>Recent monitoring activity</h2>
        {data.recentActivity.length === 0
          ? <p>No browser events are recorded.</p>
          : data.recentActivity.map(activity => <div className="dashboard-record" key={activity.id}>
            <strong>{activity.eventType}</strong><small>{activity.studentName} · {activity.examTitle}</small>
            <span>{formatSchedule(activity.recordedAtUtc)}</span>
          </div>)}
      </section>
    </div>

    <section className="card exam-section"><h2>Quick actions</h2><div className="actions">
      {role === 'Administrator' && <Link className="exam-link primary" to="/admin/users">Manage users</Link>}
      <Link className="exam-link" to="/subjects">Subjects</Link>
      <Link className="exam-link" to="/questions">Question bank</Link>
      <Link className="exam-link" to="/exams">Examinations</Link>
      <Link className="exam-link" to="/results">Results</Link>
      <Link className="exam-link" to="/monitoring">Monitoring</Link>
    </div></section>
  </section>
}
