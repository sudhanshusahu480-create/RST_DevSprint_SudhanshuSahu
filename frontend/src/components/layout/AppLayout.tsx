import { BookOpen, CalendarDays, Layers, LogOut, Menu, Users, UserRound, X } from 'lucide-react'
import { useState } from 'react'
import { NavLink, Outlet, Navigate } from 'react-router-dom'
import { useAuth } from '../../contexts/Auth'
import { Brand } from '../ui/Controls'
import type { Role } from '../../types/api'

export function ProtectedRoute({ role, roles }: { role?: Role; roles?: Role[] }) {
  const { user } = useAuth()
  if (!user) return <Navigate to="/login" replace />
  if ((role && user.role !== role) || (roles && !roles.includes(user.role))) return <Navigate to="/" replace />
  return <Outlet />
}

export default function AppLayout() {
  const { user, logout } = useAuth()
  const [open, setOpen] = useState(false)
  if (!user) return null
  return <div className="workspace" onKeyDown={event => {
    if (event.key === 'Escape') setOpen(false)
  }}>
    <header>
      <button className="icon mobile" aria-label="Toggle navigation" aria-expanded={open}
        aria-controls="navigation" onClick={() => setOpen(!open)}>{open ? <X /> : <Menu />}</button>
      <Brand />
      <div className="person"><span className="avatar">{user.displayName[0].toUpperCase()}</span>
        <div><strong>{user.displayName}</strong><small>{user.role}</small></div>
      </div>
    </header>
    <aside id="navigation" className={open ? 'open' : ''}>
      <nav onClick={() => setOpen(false)}>
        {user.role === 'Administrator' && <NavLink to="/admin/dashboard"><Layers />Dashboard</NavLink>}
        {user.role === 'Examiner' && <NavLink to="/examiner/dashboard"><Layers />Dashboard</NavLink>}
        {user.role === 'Student' && <>
          <NavLink to="/student/dashboard"><Layers />Dashboard</NavLink>
          <NavLink to="/student/exams"><CalendarDays />My Examinations</NavLink>
          <NavLink to="/student/results"><BookOpen />My Results</NavLink>
        </>}
        {user.role === 'Administrator' && <NavLink to="/admin/users"><Users />Users</NavLink>}
        {user.role !== 'Student' && <>
          <NavLink to="/subjects"><Layers />Subjects</NavLink>
          <NavLink to="/questions"><BookOpen />Question Bank</NavLink>
          <NavLink to="/exams"><CalendarDays />Examinations</NavLink>
          <NavLink to="/results"><BookOpen />Results</NavLink>
          <NavLink to="/monitoring"><BookOpen />Monitoring</NavLink>
        </>}
        <NavLink to="/profile"><UserRound />My profile</NavLink>
      </nav>
      <button className="plain" onClick={() => logout()}><LogOut />Sign out</button>
    </aside>
    <main className="content"><Outlet /></main>
  </div>
}

export function ProfilePage() {
  const { user } = useAuth()
  if (!user) return null
  return <section>
    <h1>My profile</h1>
    <dl className="card profile">
      <dt>Name</dt><dd>{user.displayName}</dd>
      <dt>Email address</dt><dd>{user.email}</dd>
      <dt>Role</dt><dd>{user.role}</dd>
      <dt>Account created</dt><dd>{new Date(user.createdAtUtc).toLocaleDateString()}</dd>
    </dl>
  </section>
}
