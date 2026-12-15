export interface StudentExam {
  id: number; title: string; subject: string; instructions: string | null
  questionCount: number; totalMarks: number; passingMarks: number; durationMinutes: number | null
  startsAtUtc: string; endsAtUtc: string; status: 'Upcoming' | 'Available' | 'In Progress' | 'Submitted' | 'Closed'
  startedAtUtc: string | null; submittedAtUtc: string | null; publishedResultId: number | null
}
export interface AttemptView {
  id: number; title: string; status: string; deadlineAtUtc: string; serverTimeUtc: string
  publishedResultId: number | null
  questions: { id: number; prompt: string; marks: number; selectedOptionId: number | null;
    options: { id: number; text: string }[] }[]
}
export interface ResultView {
  id: number; examId: number; examTitle: string; subject: string; studentName: string; studentId: number
  examDate: string; submittedAtUtc: string; submissionReason: string; published: boolean
  awardedMarks: number; totalMarks: number; percentage: number; passed: boolean
  totalQuestions: number; correct: number; incorrect: number; answered: number; unanswered: number
}
export interface StudentDashboard {
  total: number; available: number; upcoming: number; completed: number; averageScore: number | null
  activity: { title: string; action: string; time: string }[]; recentResults: ResultView[]
}

export type ActivityEventType = 'TabSwitch' | 'WindowBlur' | 'FullscreenExit' | 'Copy' | 'Paste' | 'ContextMenu'
export interface ActivityView {
  id: number; attemptId: number; examId: number; studentId: number; studentName: string; examTitle: string
  attemptStatus: string; eventType: ActivityEventType; recordedAtUtc: string; warningMessage: string | null
}
export interface ActivityPage {
  items: ActivityView[]; total: number; page: number; pageSize: number
  summary: {
    tabSwitches: number; windowFocusLosses: number; fullscreenExits: number
    copyEvents: number; pasteEvents: number; contextMenuEvents: number
  }
}

export interface RoleDashboard {
  totalStudents: number; totalExaminers: number; totalSubjects: number; assignedSubjects: number
  totalExaminations: number; upcomingExaminations: number; activeExaminations: number
  completedExaminations: number; assignedStudents: number; participation: number
  submittedAttempts: number; pendingAttempts: number; publishedResults: number
  unpublishedResults: number; passedResults: number; failedResults: number
  monitoringEvents: number
  recentExaminations: {
    id: number; title: string; subject: string; status: string
    startsAtUtc: string; endsAtUtc: string; assignments: number; submittedAttempts: number
  }[]
  recentActivity: {
    id: number; studentName: string; examTitle: string; eventType: string; recordedAtUtc: string
  }[]
}
