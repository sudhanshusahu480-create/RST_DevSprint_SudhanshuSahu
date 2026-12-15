import { useCallback, useState } from 'react'
import { useAuth } from '../../contexts/Auth'
import { CatalogResults, CatalogSearch } from '../catalog/CatalogControls'
import { useCatalog } from '../catalog/catalogData'
import { difficulties } from '../../types/catalog'
import type { ExamQuestionChoice, ExamStudentChoice } from '../../types/exams'

export function QuestionPicker({ subjectId, selected, toggle }: {
  subjectId: number; selected: ExamQuestionChoice[]; toggle: (item: ExamQuestionChoice) => void
}) {
  const { api } = useAuth()
  const [difficulty, setDifficulty] = useState('')
  const list = useCallback((query: URLSearchParams, signal: AbortSignal) =>
    api.examQuestionChoices(subjectId, query, signal), [api, subjectId])
  const catalog = useCatalog(list, difficulty ? new URLSearchParams({ difficulty }).toString() : '')
  return <div className="exam-picker">
    <div className="filters">
      <CatalogSearch label="Search examination questions" value={catalog.search} change={catalog.setSearch} />
      <select aria-label="Question difficulty" value={difficulty} onChange={event => { setDifficulty(event.target.value); catalog.setPage(1) }}>
        <option value="">All difficulties</option>
        {difficulties.map(value => <option key={value}>{value}</option>)}
      </select>
    </div>
    <CatalogResults state={catalog} empty="No eligible questions match these filters.">{items => <ul className="exam-options">
      {items.map(question => <li key={question.id}><label>
        <input type="checkbox" checked={selected.some(item => item.id === question.id)} onChange={() => toggle(question)} />
        <span>{question.prompt}<small>{question.difficulty} · {question.marks} marks</small></span>
      </label></li>)}
    </ul>}</CatalogResults>
  </div>
}

export function StudentPicker({ subjectId, selected, toggle }: {
  subjectId: number; selected: ExamStudentChoice[]; toggle: (item: ExamStudentChoice) => void
}) {
  const { api } = useAuth()
  const list = useCallback((query: URLSearchParams, signal: AbortSignal) =>
    api.eligibleExamStudents(subjectId, query, signal), [api, subjectId])
  const catalog = useCatalog(list)
  return <div className="exam-picker">
    <div className="filters"><CatalogSearch label="Search eligible students" value={catalog.search} change={catalog.setSearch} /></div>
    <CatalogResults state={catalog} empty="No eligible students match your search.">{items => <ul className="exam-options">
      {items.map(student => <li key={student.id}><label>
        <input type="checkbox" checked={selected.some(item => item.id === student.id)} onChange={() => toggle(student)} />
        <span>{student.displayName}<small>{student.email}</small></span>
      </label></li>)}
    </ul>}</CatalogResults>
  </div>
}
