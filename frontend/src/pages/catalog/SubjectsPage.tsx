import { useEffect, useState, type FormEvent } from 'react'
import { Pencil, Plus, Trash2 } from 'lucide-react'
import { Alert, Modal, Spinner } from '../../components/ui/Controls'
import { useAuth } from '../../contexts/Auth'
import { errorMessage } from '../../services/api'
import type { User } from '../../types/api'
import type { Subject } from '../../types/catalog'
import { CatalogResults, CatalogSearch } from './CatalogControls'
import { loadChoices, useCatalog } from './catalogData'

function SubjectEditor({ subject, removing, close, saved }: {
  subject?: Subject; removing: boolean; close: () => void; saved: (message: string) => void
}) {
  const { api } = useAuth()
  const [examiners, setExaminers] = useState<User[]>()
  const [selected, setSelected] = useState(subject?.examinerIds ?? [])
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  useEffect(() => {
    if (removing) return
    const controller = new AbortController()
    void loadChoices(api.list, controller.signal, 'role=Examiner&isActive=true').then(setExaminers).catch(failure => {
      if (!controller.signal.aborted) setError(errorMessage(failure))
    })
    return () => controller.abort()
  }, [api, removing])

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy) return
    const data = new FormData(event.currentTarget)
    const name = String(data.get('name') ?? '').trim()
    if (!removing && !name) { setError('Enter a subject name.'); return }
    setBusy(true)
    setError('')
    try {
      if (removing && subject) await api.deleteSubject(subject.id)
      else await api.saveSubject({ name, description: String(data.get('description')).trim() || null, examinerIds: selected }, subject?.id)
      saved(removing ? 'Subject deleted.' : subject ? 'Subject updated.' : 'Subject created.')
    } catch (failure) {
      setError(errorMessage(failure))
      setBusy(false)
    }
  }

  const unavailable = selected.filter(id => !examiners?.some(examiner => examiner.id === id))
  return <Modal title={removing ? 'Delete subject' : subject ? 'Edit subject' : 'Create subject'} close={close} busy={busy}>
    <form onSubmit={submit}>
      {removing ? <p>Delete <strong>{subject?.name}</strong>? Subjects referenced by questions or exams are protected.</p> : <>
        <label>Subject name<input name="name" required maxLength={120} defaultValue={subject?.name} /></label>
        <label>Description<textarea name="description" rows={3} maxLength={1000} defaultValue={subject?.description ?? ''} /></label>
        <fieldset>
          <legend>Assigned examiners</legend>
          {!examiners ? <p role="status">Loading examiners…</p>
            : !examiners.length && !unavailable.length ? <p>No active examiners available.</p> : null}
          {examiners && <div className="catalog-choices">
            {[...examiners.map(examiner => ({ id: examiner.id, label: examiner.displayName + ' · ' + examiner.email })),
              ...unavailable.map(id => ({ id, label: 'Unavailable examiner #' + id }))].map(examiner =>
              <label key={examiner.id}><input type="checkbox" checked={selected.includes(examiner.id)}
                onChange={event => setSelected(event.target.checked ? [...selected, examiner.id] : selected.filter(id => id !== examiner.id))} />
                {examiner.label}</label>)}
          </div>}
        </fieldset>
      </>}
      {error && <Alert>{error}</Alert>}
      <div className="actions"><button type="button" onClick={close} disabled={busy}>Cancel</button>
        <button className="primary" disabled={busy || (!removing && !examiners)}>{busy && <Spinner />}{removing ? 'Delete subject' : 'Save subject'}</button></div>
    </form>
  </Modal>
}

export default function SubjectsPage() {
  const { api, user } = useAuth()
  const admin = user?.role === 'Administrator'
  const catalog = useCatalog(api.subjects)
  const [editor, setEditor] = useState<{ subject?: Subject; removing: boolean }>()
  const [notice, setNotice] = useState('')
  return <section>
    <div className="row heading"><div><h1>Subjects</h1><p>{admin ? 'Manage subjects and examiner access.' : 'Browse your assigned subjects.'}</p></div>
      {admin && <button className="primary" onClick={() => setEditor({ removing: false })}><Plus />Create subject</button>}</div>
    {notice && <Alert success>{notice}</Alert>}
    <div className="card">
      <div className="filters"><CatalogSearch label="Search subjects" value={catalog.search} change={catalog.setSearch} /></div>
      <CatalogResults state={catalog} empty="No subjects match your search.">{items => <ul className="catalog-list">
        {items.map(subject => <li key={subject.id}>
          <div><h2>{subject.name}</h2>{subject.description && <p>{subject.description}</p>}
            {admin && <small>{subject.examinerIds?.length ?? 0} assigned examiners</small>}</div>
          {admin && <div className="actions">
            <button className="icon" aria-label={'Edit ' + subject.name} onClick={() => setEditor({ subject, removing: false })}><Pencil /></button>
            <button className="icon" aria-label={'Delete ' + subject.name} onClick={() => setEditor({ subject, removing: true })}><Trash2 /></button>
          </div>}
        </li>)}
      </ul>}</CatalogResults>
    </div>
    {editor && <SubjectEditor {...editor} close={() => setEditor(undefined)} saved={message => {
      setEditor(undefined); setNotice(message); catalog.refresh()
    }} />}
  </section>
}
