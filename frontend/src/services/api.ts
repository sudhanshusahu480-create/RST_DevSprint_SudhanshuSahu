import type { Profile, Session, User, UserPage } from '../types/api'
import type { CatalogPage, Question, QuestionInput, Subject, SubjectInput } from '../types/catalog'
import type { ExamDetails, ExamDraft, ExamPage, ExamQuestionChoice, ExamStudentChoice } from '../types/exams'
import type {
  AttemptView,
  ResultView,
  StudentDashboard,
  StudentExam,
  ActivityEventType,
  ActivityPage,
  RoleDashboard,
} from '../types/student'

const base = (import.meta.env.VITE_API_URL || import.meta.env.REACT_APP_API_URL || 'http://localhost:5000').replace(/\/$/, '')
const messages: Record<number, string> = {
  400: 'Check the supplied details and try again.',
  401: 'Invalid email or password.',
  403: 'You do not have permission to perform this action.',
  404: 'This user could not be found.',
  409: 'This change conflicts with an existing account.',
  429: 'Too many attempts. Wait a minute before signing in again.',
  500: 'The server could not complete your request. Please try again.',
}

export function errorMessage(error: unknown) {
  return error instanceof Error ? error.message : 'Something went wrong. Please try again.'
}

export function createApi(token?: string, expired?: () => void) {
  async function request<T>(path: string, method = 'GET', body?: object, signal?: AbortSignal): Promise<T> {
    const headers = new Headers()
    if (body) headers.set('Content-Type', 'application/json')
    if (token) headers.set('Authorization', 'Bearer ' + token)
    let response: Response
    try {
      response = await fetch(base + '/api' + path, {
        method, headers, body: JSON.stringify(body), signal, credentials: 'omit',
      })
    } catch {
      throw new Error('Unable to reach ExamSphere. Check your connection and try again.')
    }
    if (!response.ok) {
      if (response.status === 401 && token) expired?.()
      const problem = await response.json().catch(() => null)
      if ([400, 404, 409].includes(response.status) && problem?.title) throw new Error(problem.title)
      throw new Error(messages[response.status] || 'Service unavailable. Please try again.')
    }
    return response.status === 204 ? undefined as T : response.json() as Promise<T>
  }
  return {
    login: (email: string, password: string) => request<Session>('/auth/login', 'POST', { email, password }),
    me: () => request<User>('/auth/me'),
    list: (query: URLSearchParams, signal: AbortSignal) => request<UserPage>('/users?' + query, 'GET', undefined, signal),
    create: (profile: Profile, password: string) => request<User>('/users', 'POST', { ...profile, password }),
    update: (id: number, profile: Profile) => request<User>('/users/' + id, 'PUT', profile),
    status: (id: number, isActive: boolean) => request<User>('/users/' + id + '/status', 'PATCH', { isActive }),
    subjects: (query: URLSearchParams, signal: AbortSignal) =>
      request<CatalogPage<Subject>>('/subjects?' + query, 'GET', undefined, signal),
    saveSubject: (input: SubjectInput, id?: number) =>
      request<Subject>(id === undefined ? '/subjects' : '/subjects/' + id, id === undefined ? 'POST' : 'PUT', input),
    deleteSubject: (id: number) => request<void>('/subjects/' + id, 'DELETE'),
    questions: (query: URLSearchParams, signal: AbortSignal) =>
      request<CatalogPage<Question>>('/questions?' + query, 'GET', undefined, signal),
    saveQuestion: (input: QuestionInput, id?: number) =>
      request<Question>(id === undefined ? '/questions' : '/questions/' + id, id === undefined ? 'POST' : 'PUT', input),
    deleteQuestion: (id: number) => request<void>('/questions/' + id, 'DELETE'),
    exams: (query: URLSearchParams, signal: AbortSignal) =>
      request<ExamPage>('/exams?' + query, 'GET', undefined, signal),
    exam: (id: number, signal: AbortSignal) => request<ExamDetails>('/exams/' + id + '/review', 'GET', undefined, signal),
    saveExam: (draft: ExamDraft, id?: number) =>
      request<ExamDetails>(id === undefined ? '/exams' : '/exams/' + id, id === undefined ? 'POST' : 'PUT', draft),
    deleteExam: (id: number) => request<void>('/exams/' + id, 'DELETE'),
    publishExam: (id: number) => request<ExamDetails>('/exams/' + id + '/publish', 'POST'),
    examQuestionChoices: (subjectId: number, query: URLSearchParams, signal: AbortSignal) =>
      request<CatalogPage<ExamQuestionChoice>>('/exams/question-choices?subjectId=' + subjectId + '&' + query, 'GET', undefined, signal),
    eligibleExamStudents: (subjectId: number, query: URLSearchParams, signal: AbortSignal) =>
      request<CatalogPage<ExamStudentChoice>>('/exams/eligible-students?subjectId=' + subjectId + '&' + query, 'GET', undefined, signal),
    dashboard: (signal: AbortSignal) =>
      request<StudentDashboard>('/student/dashboard', 'GET', undefined, signal),
    studentExams: (signal: AbortSignal) =>
      request<StudentExam[]>('/student/exams', 'GET', undefined, signal),
    startAttempt: (examId: number) =>
      request<AttemptView>('/student/exams/' + examId + '/start', 'POST'),
    attempt: (examId: number) =>
      request<AttemptView>('/student/exams/' + examId + '/attempt', 'GET'),
    answer: (examId: number, questionId: number, selectedOptionId: number | null) =>
      request<void>('/student/exams/' + examId + '/answers/' + questionId, 'PUT', { selectedOptionId }),
    submitAttempt: (examId: number) =>
      request<void>('/student/exams/' + examId + '/submit', 'POST'),
    studentResults: (query: URLSearchParams, signal: AbortSignal) =>
      request<CatalogPage<ResultView>>('/student/results?' + query, 'GET', undefined, signal),
    studentResult: (id: number, signal: AbortSignal) =>
      request<ResultView>('/student/results/' + id, 'GET', undefined, signal),
    results: (query: URLSearchParams, signal: AbortSignal) =>
      request<CatalogPage<ResultView>>('/results?' + query, 'GET', undefined, signal),
    examResults: (examId: number, query: URLSearchParams, signal: AbortSignal) =>
      request<CatalogPage<ResultView>>('/exams/' + examId + '/results?' + query, 'GET', undefined, signal),
    publishResult: (id: number) =>
      request<ResultView>('/results/' + id + '/publish', 'POST'),
    recordActivity: (attemptId: number, eventType: ActivityEventType) =>
      request<void>('/attempts/' + attemptId + '/activity', 'POST', { eventType }),
    examActivity: (examId: number, query: URLSearchParams, signal: AbortSignal) =>
      request<ActivityPage>('/exams/' + examId + '/activity?' + query, 'GET', undefined, signal),
    administratorDashboard: (signal: AbortSignal) =>
      request<RoleDashboard>('/dashboard/administrator', 'GET', undefined, signal),
    examinerDashboard: (signal: AbortSignal) =>
      request<RoleDashboard>('/dashboard/examiner', 'GET', undefined, signal),
  }
}
