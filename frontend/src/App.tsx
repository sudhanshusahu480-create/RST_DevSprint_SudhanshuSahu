import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import AuthProvider from './contexts/AuthProvider'
import { useAuth } from './contexts/Auth'
import AppLayout, { ProfilePage, ProtectedRoute } from './components/layout/AppLayout'
import Login from './pages/auth/Login'
import UsersPage from './pages/admin/UsersPage'
import SubjectsPage from './pages/catalog/SubjectsPage'
import QuestionsPage from './pages/catalog/QuestionsPage'

function AppRoutes() {
  const { user } = useAuth()
  const home = user?.role === 'Administrator' ? '/admin/users' : '/profile'
  return <Routes>
    <Route path="/login" element={user ? <Navigate to={home} replace /> : <Login />} />
    <Route element={<ProtectedRoute />}>
      <Route element={<AppLayout />}>
        <Route path="/profile" element={<ProfilePage />} />
        <Route element={<ProtectedRoute roles={['Administrator', 'Examiner']} />}>
          <Route path="/subjects" element={<SubjectsPage />} />
          <Route path="/questions" element={<QuestionsPage />} />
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
