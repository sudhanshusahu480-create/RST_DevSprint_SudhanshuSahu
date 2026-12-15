import type { ExamStatus } from '../../types/exams'

export function ExamBadge({ status }: { status: ExamStatus }) {
  const color = { Draft: 'Student', Upcoming: 'Administrator', Active: 'Examiner', Completed: 'Student' }[status]
  return <span className={'badge ' + color}>{status}</span>
}
