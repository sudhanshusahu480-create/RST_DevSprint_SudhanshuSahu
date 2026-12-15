import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { Alert, Modal, Spinner } from '../../components/ui/Controls'
import { useAuth } from '../../contexts/Auth'
import { errorMessage } from '../../services/api'
import type { Subject } from '../../types/catalog'
import type { ExamDetails, ExamDraft, ExamQuestionChoice, ExamStudentChoice } from '../../types/exams'
import { loadChoices } from '../catalog/catalogData'
import { ExamBadge } from './ExamBadge'
import { QuestionPicker, StudentPicker } from './ExamChoices'
import { formatSchedule, localInput, timezone, utcInput } from './schedule'

function toggle<T extends { id: number }>(items: T[], item: T) {
  return items.some(existing => existing.id === item.id)
    ? items.filter(existing => existing.id !== item.id) : [...items, item]
}

function DraftEditor({ initial, subjects, review }: { initial?: ExamDetails; subjects: Subject[]; review: boolean }) {
  const { api } = useAuth()
  const navigate = useNavigate()
  const summary = useRef<HTMLElement>(null)
  const [details, setDetails] = useState(initial)
  const [subjectId, setSubjectId] = useState(initial?.exam.subjectId ?? 0)
  const [questions, setQuestions] = useState<ExamQuestionChoice[]>(initial?.questions ?? [])
  const [students, setStudents] = useState<ExamStudentChoice[]>(initial?.students ?? [])
  const [dirty, setDirty] = useState(!initial)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [confirm, setConfirm] = useState<'publish' | 'delete'>()
  const published = details?.exam.isPublished ?? false
  const total = (questions.reduce((sum, question) => sum + Math.round(question.marks * 100), 0) / 100).toFixed(2)

  useEffect(() => { if (review) summary.current?.focus() }, [review])

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy || published) return
    const data = new FormData(event.currentTarget)
    setError('')
    setNotice('')
    setBusy(true)
    try {
      const read = (key: string) => String(data.get(key) ?? '')
      const draft: ExamDraft = {
        title: read('title').trim(), subjectId,
        description: read('description'), instructions: read('instructions'),
        startsAtUtc: utcInput(read('startsAtUtc'), details?.exam.startsAtUtc),
        endsAtUtc: utcInput(read('endsAtUtc'), details?.exam.endsAtUtc),
        durationMinutes: read('durationMinutes') ? Number(read('durationMinutes')) : null,
        passingMarks: Number(read('passingMarks')), unansweredQuestionMarks: Number(read('unansweredQuestionMarks')),
        questionIds: questions.map(question => question.id), studentIds: students.map(student => student.id),
      }
      const saved = await api.saveExam(draft, details?.exam.id)
      if (!details) { navigate('/exams/' + saved.exam.id + '?saved=1', { replace: true }); return }
      setDetails(saved)
      setQuestions(saved.questions)
      setStudents(saved.students)
      setDirty(false)
      setNotice('Draft saved.')
    } catch (failure) {
      setError(errorMessage(failure))
    } finally {
      setBusy(false)
    }
  }

  async function confirmAction() {
    if (!details || !confirm || busy) return
    setBusy(true)
    setError('')
    try {
      if (confirm === 'delete') {
        await api.deleteExam(details.exam.id)
        navigate('/exams?deleted=1')
      } else {
        setDetails(await api.publishExam(details.exam.id))
        setNotice('Examination published.')
      }
      setConfirm(undefined)
    } catch (failure) {
      setError(errorMessage(failure))
      setConfirm(undefined)
    } finally {
      setBusy(false)
    }
  }

  return <>
    <form className="exam-editor" id="exam-editor" onSubmit={save} onChange={event => {
      if (event.target.name) setDirty(true)
    }}>
      <section className="card exam-section"><h2>Examination details</h2>
        <fieldset disabled={published || busy}>
          <label>Title<input required name="title" maxLength={200} defaultValue={initial?.exam.title} /></label>
          <label>Subject<select required name="subjectId" value={subjectId || ''} onChange={event => {
            setSubjectId(Number(event.target.value))
            setQuestions([])
            setStudents([])
          }}>
            <option value="">Choose a subject</option>
            {subjects.map(subject => <option key={subject.id} value={subject.id}>{subject.name}</option>)}
          </select></label>
          <label>Description<textarea name="description" rows={2} maxLength={2000} defaultValue={initial?.description ?? ''} /></label>
          <label>Instructions<textarea name="instructions" rows={3} maxLength={4000} defaultValue={initial?.instructions ?? ''} /></label>
        </fieldset>
      </section>
      <section className="card exam-section"><h2>Question selection</h2>
        <p>{questions.length} selected · {total} total marks</p>
        <ul className="exam-selected">{questions.map(question => <li key={question.id}>
          <span>{question.prompt} · {question.marks} marks</span>
          {!published && <button type="button" disabled={busy} onClick={() => { setQuestions(toggle(questions, question)); setDirty(true) }}>Remove</button>}
        </li>)}</ul>
        {!published && subjectId > 0 && <QuestionPicker key={subjectId} subjectId={subjectId} selected={questions}
          toggle={question => { if (!busy) { setQuestions(toggle(questions, question)); setDirty(true) } }} />}
        {!published && !subjectId && <p>Choose a subject to see available questions.</p>}
      </section>
      <section className="card exam-section"><h2>Marking configuration</h2>
        <fieldset disabled={published || busy}>
          <label>Passing marks<input name="passingMarks" type="number" min={0} max={total} step=".01" required defaultValue={initial?.passingMarks ?? 0} /></label>
          <label>Unanswered question marks<input name="unansweredQuestionMarks" type="number" step=".01" required defaultValue={initial?.unansweredQuestionMarks ?? 0} /></label>
        </fieldset>
      </section>
      <section className="card exam-section"><h2>Schedule and duration</h2><p>Local timezone · {timezone}</p>
        <fieldset disabled={published || busy}>
          <label>Start time<input name="startsAtUtc" type="datetime-local" required defaultValue={localInput(initial?.exam.startsAtUtc)} /></label>
          <label>End time<input name="endsAtUtc" type="datetime-local" required defaultValue={localInput(initial?.exam.endsAtUtc)} /></label>
          <label>Duration in minutes (optional)<input name="durationMinutes" type="number" min={1} max={2147483647} step={1} defaultValue={initial?.durationMinutes ?? ''} /></label>
        </fieldset>
      </section>
      <section className="card exam-section"><h2>Student assignment</h2>
        <p>{students.length} selected</p>
        <ul className="exam-selected">{students.map(student => <li key={student.id}>
          <span>{student.displayName}{!student.isEligible && ' (ineligible)'}</span>
          {!published && <button type="button" disabled={busy} onClick={() => { setStudents(toggle(students, student)); setDirty(true) }}>Remove</button>}
        </li>)}</ul>
        {!published && subjectId > 0 && <StudentPicker key={subjectId} subjectId={subjectId} selected={students}
          toggle={student => { if (!busy) { setStudents(toggle(students, student)); setDirty(true) } }} />}
        {!published && !subjectId && <p>Choose a subject to look up eligible students.</p>}
      </section>
    </form>
    <section className="card exam-section exam-review" tabIndex={-1} ref={summary}>
      <h2>Review and publication</h2>
      {details && <>
        <div className="catalog-badges"><ExamBadge status={details.exam.status} /></div>
        <dl className="exam-summary">
          <dt>Examination</dt><dd>{details.exam.title} · {details.exam.subjectName}</dd>
          <dt>Schedule</dt><dd>{formatSchedule(details.exam.startsAtUtc)} – {formatSchedule(details.exam.endsAtUtc)}</dd>
          <dt>Duration</dt><dd>{details.durationMinutes ? details.durationMinutes + ' minutes' : 'Until scheduled end'}</dd>
          <dt>Marking</dt><dd>{details.exam.totalMarks} total · {details.passingMarks} to pass · {details.unansweredQuestionMarks} per unanswered question</dd>
          <dt>Content</dt><dd>{details.questions.length} questions · {details.students.length} assigned students</dd>
          <dt>Server time at review</dt><dd>{formatSchedule(details.serverTimeUtc)} ({timezone})</dd>
        </dl>
      </>}
      {!published && dirty && <p>Save the draft to review and publish its current configuration.</p>}
      {!dirty && details && details.publicationIssues.length > 0 && <ul>
        {details.publicationIssues.map(issue => <li key={issue}>{issue}</li>)}
      </ul>}
      {error && <Alert>{error}</Alert>}
      {notice && <Alert success>{notice}</Alert>}
      {!published && <div className="actions">
        {details && <button type="button" onClick={() => setConfirm('delete')} disabled={busy}>Delete draft</button>}
        <button type="submit" form="exam-editor" className="primary" disabled={busy || !dirty}>{busy && <Spinner />}Save draft</button>
        {details && <button type="button" className="primary" disabled={busy || dirty || details.publicationIssues.length > 0}
          onClick={() => setConfirm('publish')}>Publish examination</button>}
      </div>}
    </section>
    {confirm && <Modal title={confirm === 'publish' ? 'Publish examination' : 'Delete draft'} close={() => setConfirm(undefined)} busy={busy}>
      <p>{confirm === 'publish' ? 'Publication locks the examination, including its questions, schedule and student assignments.' : 'Delete this draft and its question and student selections?'}</p>
      <div className="actions">
        <button type="button" disabled={busy} onClick={() => setConfirm(undefined)}>Cancel</button>
        <button type="button" disabled={busy} className="primary" onClick={() => void confirmAction()}>
          {confirm === 'publish' ? 'Confirm publication' : 'Confirm deletion'}
        </button>
      </div>
    </Modal>}
  </>
}

export default function ExamEditor() {
  const { id } = useParams()
  const { api } = useAuth()
  const [params] = useSearchParams()
  const [loaded, setLoaded] = useState<{ key: string; subjects: Subject[]; details?: ExamDetails }>()
  const [error, setError] = useState('')
  const key = id ?? 'new'
  useEffect(() => {
    const controller = new AbortController()
    setError('')
    const load = async () => {
      try {
        const [subjects, details] = await Promise.all([
          loadChoices(api.subjects, controller.signal),
          id ? api.exam(Number(id), controller.signal) : undefined,
        ])
        if (!controller.signal.aborted) setLoaded({ key: id ?? 'new', subjects, details })
      } catch (failure) {
        if (!controller.signal.aborted) setError(errorMessage(failure))
      }
    }
    void load()
    return () => controller.abort()
  }, [api, id])
  return <section>
    <div className="row heading"><h1>{id ? 'Examination' : 'Create examination'}</h1><Link className="exam-link" to="/exams">Back to examinations</Link></div>
    {params.has('saved') && <Alert success>Draft created.</Alert>}
    {error ? <Alert>{error}</Alert> : loaded?.key !== key ? <p role="status">Loading examination…</p>
      : <DraftEditor key={key} initial={loaded.details} subjects={loaded.subjects} review={params.has('review')} />}
  </section>
}
