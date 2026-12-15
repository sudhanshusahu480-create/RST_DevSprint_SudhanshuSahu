import { useEffect, useState } from 'react'
import { Pencil, Plus, Trash2 } from 'lucide-react'
import { Alert } from '../../components/ui/Controls'
import { useAuth } from '../../contexts/Auth'
import { errorMessage } from '../../services/api'
import { difficulties, type Question, type Subject } from '../../types/catalog'
import { CatalogResults, CatalogSearch } from './CatalogControls'
import { loadChoices, useCatalog } from './catalogData'
import QuestionEditor from './QuestionEditor'

export default function QuestionsPage() {
  const { api } = useAuth()
  const [subjects, setSubjects] = useState<Subject[]>()
  const [subjectError, setSubjectError] = useState('')
  const [subjectFilter, setSubjectFilter] = useState('')
  const [difficulty, setDifficulty] = useState('')
  const filter = new URLSearchParams()
  if (subjectFilter) filter.set('subjectId', subjectFilter)
  if (difficulty) filter.set('difficulty', difficulty)
  const catalog = useCatalog(api.questions, filter.toString())
  const [editor, setEditor] = useState<{ question?: Question; removing: boolean }>()
  const [notice, setNotice] = useState('')
  useEffect(() => {
    const controller = new AbortController()
    void loadChoices(api.subjects, controller.signal).then(setSubjects).catch(failure => {
      if (!controller.signal.aborted) setSubjectError(errorMessage(failure))
    })
    return () => controller.abort()
  }, [api])
  return <section>
    <div className="row heading"><div><h1>Question Bank</h1><p>Manage multiple-choice questions across your subjects.</p></div>
      <button className="primary" disabled={!subjects?.length} onClick={() => setEditor({ removing: false })}><Plus />Create question</button></div>
    {notice && <Alert success>{notice}</Alert>}
    {subjectError && <Alert>{subjectError}</Alert>}
    {subjects?.length === 0 && <p className="catalog-note">A subject is required before you can create a question.</p>}
    <div className="card">
      <div className="filters">
        <CatalogSearch label="Search questions" value={catalog.search} change={catalog.setSearch} />
        <select aria-label="Filter by subject" value={subjectFilter} onChange={event => { setSubjectFilter(event.target.value); catalog.setPage(1) }}>
          <option value="">All subjects</option>{subjects?.map(subject => <option key={subject.id} value={subject.id}>{subject.name}</option>)}
        </select>
        <select aria-label="Filter by difficulty" value={difficulty} onChange={event => { setDifficulty(event.target.value); catalog.setPage(1) }}>
          <option value="">All difficulties</option>{difficulties.map(value => <option key={value}>{value}</option>)}
        </select>
      </div>
      <CatalogResults state={catalog} empty="No questions match your search.">{items => <ul className="catalog-list">
        {items.map(question => <li key={question.id}>
          <div><h2>{question.prompt}</h2><small>{question.subjectName}</small>
            <div className="catalog-badges"><span className="badge Examiner">{question.difficulty}</span>
              <span className="badge Student">{question.marks} marks</span>
              {question.isFrozen && <span className="badge Administrator">Published</span>}</div>
          </div>
          {!question.isFrozen && <div className="actions">
            <button className="icon" disabled={!subjects} aria-label={'Edit ' + question.prompt} onClick={() => setEditor({ question, removing: false })}><Pencil /></button>
            <button className="icon" aria-label={'Delete ' + question.prompt} onClick={() => setEditor({ question, removing: true })}><Trash2 /></button>
          </div>}
        </li>)}
      </ul>}</CatalogResults>
    </div>
    {editor && <QuestionEditor {...editor} subjects={subjects ?? []} close={() => setEditor(undefined)} saved={message => {
      setEditor(undefined); setNotice(message); catalog.refresh()
    }} />}
  </section>
}
