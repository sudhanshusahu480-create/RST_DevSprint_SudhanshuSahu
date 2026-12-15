import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import AuthProvider from './contexts/AuthProvider'
import { useAuth } from './contexts/Auth'
import AppLayout, { ProfilePage, ProtectedRoute } from './components/layout/AppLayout'
import Login from './pages/auth/Login'
import UsersPage from './pages/admin/UsersPage'
import SubjectsPage from './pages/catalog/SubjectsPage'
import QuestionsPage from './pages/catalog/QuestionsPage'
import ExamsPage from './pages/exams/ExamsPage'
import ExamEditor from './pages/exams/ExamEditor'
import { Dashboard, MyExams, MyResults, ResultDetail } from './pages/student/StudentPages'
import Workspace from './pages/student/Workspace'
import ResultManagementPage from './pages/results/ResultManagementPage'
import MonitoringPage from './pages/monitoring/MonitoringPage'
import RoleDashboardPage from './pages/dashboards/RoleDashboardPage'

function AppRoutes() {
  const { user } = useAuth()
  const home = user?.role === 'Administrator' ? '/admin/dashboard'
    : user?.role === 'Examiner' ? '/examiner/dashboard'
    : '/student/dashboard'
  return <Routes>
    <Route path="/login" element={user ? <Navigate to={home} replace /> : <Login />} />
    <Route element={<ProtectedRoute />}>
      <Route element={<AppLayout />}>
        <Route path="/profile" element={<ProfilePage />} />
        <Route element={<ProtectedRoute role="Administrator" />}>
          <Route path="/admin/dashboard" element={<RoleDashboardPage role="Administrator" />} />
        </Route>
        <Route element={<ProtectedRoute role="Examiner" />}>
          <Route path="/examiner/dashboard" element={<RoleDashboardPage role="Examiner" />} />
        </Route>
        <Route element={<ProtectedRoute role="Student" />}>
          <Route path="/student/dashboard" element={<Dashboard />} />
          <Route path="/student/exams" element={<MyExams />} />
          <Route path="/student/exams/:id" element={<Workspace />} />
          <Route path="/student/results" element={<MyResults />} />
          <Route path="/student/results/:id" element={<ResultDetail />} />
        </Route>
        <Route element={<ProtectedRoute roles={['Administrator', 'Examiner']} />}>
          <Route path="/subjects" element={<SubjectsPage />} />
          <Route path="/questions" element={<QuestionsPage />} />
          <Route path="/exams" element={<ExamsPage />} />
          <Route path="/exams/new" element={<ExamEditor />} />
          <Route path="/exams/:id" element={<ExamEditor />} />
          <Route path="/results" element={<ResultManagementPage />} />
          <Route path="/monitoring" element={<MonitoringPage />} />
        </Route>
        <Route element={<ProtectedRoute role="Administrator" />}>
          <Route path="/admin/users" element={<UsersPage />} />
        </Route>
      </Route>
    </Route>
    <Route path="*" element={<Navigate to={user ? home : '/login'} replace />} />
  </Routes>
}

export default function App() {
  return <BrowserRouter><AuthProvider><AppRoutes /></AuthProvider></BrowserRouter>
}
