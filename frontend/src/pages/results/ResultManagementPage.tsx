import { useCallback, useState } from 'react'
import { Alert } from '../../components/ui/Controls'
import { useAuth } from '../../contexts/Auth'
import { errorMessage } from '../../services/api'
import { formatSchedule } from '../exams/schedule'
import type { ResultView } from '../../types/student'
import { PortalState } from '../student/PortalState'
import { usePortalData } from '../student/usePortalData'

export default function ResultManagementPage() {
  const { api } = useAuth()
  const [failure, setFailure] = useState('')
  const [publishing, setPublishing] = useState<number>()
  const load = useCallback((signal: AbortSignal) => {
    const query = new URLSearchParams({ page: '1', pageSize: '100' })
    return api.results(query, signal)
  }, [api])
  const { data, error, reload } = usePortalData(load)

  async function publish(result: ResultView) {
    setPublishing(result.id)
    setFailure('')
    try {
      await api.publishResult(result.id)
      reload()
    } catch (failure) {
      setFailure(errorMessage(failure))
    } finally {
      setPublishing(undefined)
    }
  }

  return <section>
    <div className="row heading"><h1>Results</h1><button onClick={reload}>Refresh</button></div>
    {failure && <Alert>{failure}</Alert>}
    {!data ? <PortalState error={error} retry={reload}/> : data.items.length === 0
      ? <div className="card empty">No examination results are available.</div>
      : data.items.map(result => <article className="card exam-section" key={result.id}>
        <h2>{result.examTitle}</h2>
        <p>{result.subject} · {result.studentName} · {formatSchedule(result.examDate)}</p>
        <p>{result.awardedMarks} / {result.totalMarks} · {result.percentage.toFixed(2)}% · {result.passed ? 'Pass' : 'Fail'} · {result.published ? 'Published' : 'Unpublished'}</p>
        <p>Answered {result.answered}, unanswered {result.unanswered}, correct {result.correct}, incorrect {result.incorrect}</p>
        {!result.published && <button className="primary" disabled={publishing === result.id}
          onClick={() => void publish(result)}>{publishing === result.id ? 'Publishing…' : 'Publish result'}</button>}
      </article>)}
  </section>
}
