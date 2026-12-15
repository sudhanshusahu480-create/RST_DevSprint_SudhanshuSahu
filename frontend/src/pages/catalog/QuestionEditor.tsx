import { useState, type FormEvent } from 'react'
import { Alert, Modal, Spinner } from '../../components/ui/Controls'
import { useAuth } from '../../contexts/Auth'
import { errorMessage } from '../../services/api'
import { difficulties, type Difficulty, type Question, type Subject } from '../../types/catalog'

export default function QuestionEditor({ question, subjects, removing, close, saved }: {
  question?: Question; subjects: Subject[]; removing: boolean; close: () => void; saved: (message: string) => void
}) {
  const { api } = useAuth()
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy) return
    const data = new FormData(event.currentTarget)
    if (!removing) {
      const texts = Array.from({ length: 4 }, (_, index) => String(data.get('option' + index)).trim())
      if (texts.some(text => !text) || new Set(texts.map(text => text.toLowerCase())).size !== 4) {
        setError('Enter four different, nonblank options.')
        return
      }
      if (!String(data.get('prompt')).trim()) { setError('Enter the question text.'); return }
    }
    setBusy(true)
    setError('')
    try {
      if (removing && question) await api.deleteQuestion(question.id)
      else await api.saveQuestion({
        prompt: String(data.get('prompt')).trim(), subjectId: Number(data.get('subject')),
        difficulty: String(data.get('difficulty')) as Difficulty, marks: Number(data.get('marks')),
        options: Array.from({ length: 4 }, (_, index) => ({
          text: String(data.get('option' + index)).trim(), isCorrect: data.get('correct') === String(index),
        })),
      }, question?.id)
      saved(removing ? 'Question deleted.' : question ? 'Question updated.' : 'Question created.')
    } catch (failure) {
      setError(errorMessage(failure))
      setBusy(false)
    }
  }

  return <Modal title={removing ? 'Delete question' : question ? 'Edit question' : 'Create question'} close={close} busy={busy}>
    <form onSubmit={submit}>
      {removing ? <p>Delete <strong>{question?.prompt}</strong>? Questions used by an exam are protected.</p> : <>
        <label>Question text<textarea name="prompt" rows={3} maxLength={4000} required defaultValue={question?.prompt} /></label>
        <label>Subject<select name="subject" required defaultValue={question?.subjectId ?? ''}>
          <option value="">Choose a subject</option>
          {subjects.map(subject => <option key={subject.id} value={subject.id}>{subject.name}</option>)}
        </select></label>
        <div className="catalog-fields">
          <label>Difficulty<select name="difficulty" defaultValue={question?.difficulty ?? 'Medium'}>
            {difficulties.map(difficulty => <option key={difficulty}>{difficulty}</option>)}
          </select></label>
          <label>Marks<input name="marks" type="number" step="0.01" min="0.01" max="9999999999.99" required defaultValue={question?.marks ?? 1} /></label>
        </div>
        <fieldset><legend>Answer options</legend>
          <p>Choose the correct answer.</p>
          {Array.from({ length: 4 }, (_, index) => <div className="answer-option" key={index}>
            <label><input type="radio" name="correct" value={index} required
              defaultChecked={question?.options[index]?.isCorrect ?? false} aria-label={'Mark option ' + (index + 1) + ' correct'} /></label>
            <label>Option {index + 1}<input name={'option' + index} maxLength={1000} required defaultValue={question?.options[index]?.text} /></label>
          </div>)}
        </fieldset>
      </>}
      {error && <Alert>{error}</Alert>}
      <div className="actions"><button type="button" onClick={close} disabled={busy}>Cancel</button>
        <button className="primary" disabled={busy}>{busy && <Spinner />}{removing ? 'Delete question' : 'Save question'}</button></div>
    </form>
  </Modal>
}
