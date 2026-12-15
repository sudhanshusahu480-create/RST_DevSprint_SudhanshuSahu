import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { useAuth } from '../../contexts/Auth'
import { Alert } from '../../components/ui/Controls'
import { errorMessage } from '../../services/api'
import type { Subject } from '../../types/catalog'
import { examStatuses } from '../../types/exams'
import { CatalogResults, CatalogSearch } from '../catalog/CatalogControls'
import { loadChoices, useCatalog } from '../catalog/catalogData'

import { formatSchedule, timezone } from './schedule'
import { ExamBadge } from './ExamBadge'

export default function ExamsPage() {
  const { api } = useAuth()
  const [params] = useSearchParams()
  const [subjects, setSubjects] = useState<Subject[]>([])
  const [status, setStatus] = useState('')
  const [subject, setSubject] = useState('')
  const [error, setError] = useState('')
  const filter = new URLSearchParams()
  if (status) filter.set('status', status)
  if (subject) filter.set('subjectId', subject)
  const catalog = useCatalog(api.exams, filter.toString())
  useEffect(() => {
    const controller = new AbortController()
    void loadChoices(api.subjects, controller.signal).then(setSubjects).catch(failure => {
      if (!controller.signal.aborted) setError(errorMessage(failure))
    })
    return () => controller.abort()
  }, [api])
  return <section>
    <div className="row heading">
      <div><h1>Examinations</h1><p>Schedule, review and publish examinations.</p></div>
      <Link className="exam-link primary" to="/exams/new">Create examination</Link>
    </div>
    <p className="catalog-note">Schedule shown in {timezone}.</p>
    {params.has('deleted') && <Alert success>Draft deleted.</Alert>}
    {error && <Alert>{error}</Alert>}
    <div className="card">
      <div className="filters">
        <CatalogSearch label="Search examinations" value={catalog.search} change={catalog.setSearch} />
        <select aria-label="Filter exams by subject" value={subject} onChange={event => { setSubject(event.target.value); catalog.setPage(1) }}>
          <option value="">All subjects</option>{subjects.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
        </select>
        <select aria-label="Filter exams by status" value={status} onChange={event => { setStatus(event.target.value); catalog.setPage(1) }}>
          <option value="">All statuses</option>{examStatuses.map(value => <option key={value}>{value}</option>)}
        </select>
      </div>
      <CatalogResults state={catalog} empty="No examinations match these filters.">{items => <ul className="catalog-list">
        {items.map(exam => <li key={exam.id}>
          <div><h2>{exam.title}</h2><small>{exam.subjectName}</small>
            <p>{formatSchedule(exam.startsAtUtc)} – {formatSchedule(exam.endsAtUtc)}</p>
            <div className="catalog-badges"><ExamBadge status={exam.status} />
              <span className="badge Student">{exam.totalMarks} marks</span>
              <span className="badge Student">{exam.assignedStudentCount} students</span></div>
          </div>
          <div className="actions">
            {!exam.isPublished && <Link className="exam-link" to={'/exams/' + exam.id}>Edit</Link>}
            <Link className="exam-link" to={'/exams/' + exam.id + '?review=1'}>Review</Link>
          </div>
        </li>)}
      </ul>}</CatalogResults>
    </div>
  </section>
}
