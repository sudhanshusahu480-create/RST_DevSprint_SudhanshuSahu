import type { Difficulty, CatalogPage } from './catalog'

export const examStatuses = ['Draft', 'Upcoming', 'Active', 'Completed'] as const
export type ExamStatus = typeof examStatuses[number]
export interface ExamQuestionChoice {
  id: number
  prompt: string
  difficulty: Difficulty
  marks: number
}
export interface ExamStudentChoice {
  id: number
  displayName: string
  email: string
  isEligible: boolean
}
export interface ExamSummary {
  id: number
  title: string
  subjectId: number
  subjectName: string
  ownerId: number
  startsAtUtc: string
  endsAtUtc: string
  totalMarks: number
  assignedStudentCount: number
  status: ExamStatus
  isPublished: boolean
}
export interface ExamDetails {
  exam: ExamSummary
  description: string | null
  instructions: string | null
  durationMinutes: number | null
  passingMarks: number
  unansweredQuestionMarks: number
  publishedAtUtc: string | null
  questions: ExamQuestionChoice[]
  students: ExamStudentChoice[]
  publicationIssues: string[]
  serverTimeUtc: string
}
export interface ExamDraft {
  title: string
  subjectId: number
  description: string
  instructions: string
  startsAtUtc: string
  endsAtUtc: string
  durationMinutes: number | null
  passingMarks: number
  unansweredQuestionMarks: number
  questionIds: number[]
  studentIds: number[]
}
export type ExamPage = CatalogPage<ExamSummary> & { serverTimeUtc: string }
