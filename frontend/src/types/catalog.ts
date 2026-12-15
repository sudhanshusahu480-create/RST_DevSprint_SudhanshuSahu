export const difficulties = ['Easy', 'Medium', 'Hard'] as const
export type Difficulty = typeof difficulties[number]

export interface SubjectInput {
  name: string
  description: string | null
  examinerIds?: number[]
}
export interface Subject extends Omit<SubjectInput, 'examinerIds'> {
  id: number
  examinerIds: number[] | null
}
export interface QuestionInput {
  subjectId: number
  prompt: string
  difficulty: Difficulty
  marks: number
  options: { text: string; isCorrect: boolean }[]
}
export interface Question extends QuestionInput {
  id: number
  subjectName: string
  isFrozen: boolean
}
export interface CatalogPage<T> {
  items: T[]
  total: number
  page: number
  pageSize: number
}
