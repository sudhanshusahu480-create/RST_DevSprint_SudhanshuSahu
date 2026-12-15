import { useEffect, useState, type FormEvent } from 'react'
import { ChevronLeft, ChevronRight, Pencil, Plus, Search, UserCheck, Users, UserX } from 'lucide-react'
import { Alert, Modal, PasswordInput, Spinner } from '../../components/ui/Controls'
import { useAuth } from '../../contexts/Auth'
import { errorMessage } from '../../services/api'
import { roles, type Role, type User, type UserPage } from '../../types/api'

type Action = { kind: 'create' } | { kind: 'edit' | 'status', user: User }

function UserDialog({ action, close, saved }: { action: Action, close: () => void, saved: (message: string) => void }) {
  const { api, sync } = useAuth()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const user = action.kind === 'create' ? undefined : action.user
  const statusVerb = user?.isActive ? 'Deactivate' : 'Activate'
  const title = action.kind === 'status' ? statusVerb + ' user' : user ? 'Edit user' : 'Create user'
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy) return
    const data = new FormData(event.currentTarget)
    setBusy(true)
    setError('')
    try {
      if (action.kind === 'status') {
        sync(await api.status(action.user.id, !action.user.isActive))
        saved('Account ' + statusVerb.toLowerCase() + 'd.')
      } else {
        const profile = {
          email: String(data.get('email')).trim(),
          displayName: String(data.get('displayName')).trim(),
          role: String(data.get('role')) as Role,
        }
        if (user) sync(await api.update(user.id, profile))
        else await api.create(profile, String(data.get('password')))
        saved(user ? 'User updated.' : 'User created.')
      }
    } catch (failure) {
      setError(errorMessage(failure))
      setBusy(false)
    }
  }
  return <Modal title={title} close={close} busy={busy}>
    <form onSubmit={submit}>
      {action.kind === 'status'
        ? <p>{statusVerb} access for <strong>{action.user.displayName}</strong> ({action.user.email})?
          {action.user.isActive && ' Their current session will stop working.'}</p>
        : <>
          <label>Full name<input required name="displayName" maxLength={150} defaultValue={user?.displayName} /></label>
          <label>Email address<input required name="email" type="email" maxLength={254} defaultValue={user?.email} /></label>
          <label>Role<select name="role" defaultValue={user?.role || 'Student'}>
            {roles.map(role => <option key={role}>{role}</option>)}
          </select></label>
          {!user && <PasswordInput initial />}
        </>}
      {error && <Alert>{error}</Alert>}
      <div className="actions">
        <button type="button" disabled={busy} onClick={close}>Cancel</button>
        <button disabled={busy} className="primary">{busy && <Spinner />}{action.kind === 'edit' ? 'Save changes' : title}</button>
      </div>
    </form>
  </Modal>
}

export default function UsersPage() {
  const { api } = useAuth()
  const [search, setSearch] = useState('')
  const [role, setRole] = useState('')
  const [active, setActive] = useState('')
  const [page, setPage] = useState(1)
  const [result, setResult] = useState<UserPage>()
  const [error, setError] = useState('')
  const [feedback, setFeedback] = useState('')
  const [action, setAction] = useState<Action>()
  const [revision, setRevision] = useState(0)
  useEffect(() => {
    const controller = new AbortController()
    const query = new URLSearchParams({ page: String(page), pageSize: '10' })
    if (search.trim()) query.set('search', search.trim())
    if (role) query.set('role', role)
    if (active) query.set('isActive', active)
    setResult(undefined)
    setError('')
    const timer = window.setTimeout(async () => {
      try {
        const data = await api.list(query, controller.signal)
        if (controller.signal.aborted) return
        if (!data.items.length && page > 1) setPage(1)
        else setResult(data)
      } catch (failure) {
        if (!controller.signal.aborted) setError(errorMessage(failure))
      }
    }, 250)
    return () => {
      clearTimeout(timer)
      controller.abort()
    }
  }, [api, search, role, active, page, revision])

  function filter(set: (value: string) => void, value: string) {
    set(value)
    setPage(1)
    setFeedback('')
  }
  function refresh() { setRevision(value => value + 1) }
  return <section>
    <div className="row heading"><div><h1>Users</h1><p>Manage accounts, roles and access.</p></div>
      <button className="primary" onClick={() => setAction({ kind: 'create' })}><Plus />Create user</button>
    </div>
    {feedback && <Alert success>{feedback}</Alert>}
    <div className="card directory">
      <div className="filters">
        <div className="search"><Search /><input type="search" aria-label="Search users" placeholder="Search by name or email"
          value={search} maxLength={150} onChange={event => filter(setSearch, event.target.value)} /></div>
        <select aria-label="Filter by role" value={role} onChange={event => filter(setRole, event.target.value)}>
          <option value="">All roles</option>{roles.map(value => <option key={value}>{value}</option>)}
        </select>
        <select aria-label="Filter by status" value={active} onChange={event => filter(setActive, event.target.value)}>
          <option value="">All statuses</option><option value="true">Active</option><option value="false">Inactive</option>
        </select>
      </div>
      {error ? <div className="empty"><Alert>{error}</Alert><button onClick={refresh}>Retry</button></div>
        : !result ? <div role="status" aria-label="Loading users" className="skeleton"><i /><i /><i /></div>
        : !result.items.length ? <div className="empty"><Users /><h2>No users found</h2><p>Try a different name or filter.</p></div>
        : <>
          <table aria-label="Users"><thead><tr><th>User</th><th>Role</th><th>Status</th><th>Actions</th></tr></thead>
            <tbody>{result.items.map(user => <tr key={user.id}>
              <td><strong>{user.displayName}</strong><small>{user.email}</small></td>
              <td><span className={'badge ' + user.role}>{user.role}</span></td>
              <td><span className={'badge ' + (user.isActive ? 'active' : 'inactive')}>{user.isActive ? 'Active' : 'Inactive'}</span></td>
              <td><div className="actions">
                <button className="icon" title="Edit user" aria-label={'Edit ' + user.email}
                  onClick={() => setAction({ kind: 'edit', user })}><Pencil /></button>
                <button className="icon" title={user.isActive ? 'Deactivate' : 'Activate'}
                  aria-label={(user.isActive ? 'Deactivate ' : 'Activate ') + user.email}
                  onClick={() => setAction({ kind: 'status', user })}>{user.isActive ? <UserX /> : <UserCheck />}</button>
              </div></td>
            </tr>)}</tbody>
          </table>
          <div className="row pagination">
            <span>{(page - 1) * result.pageSize + 1}–{(page - 1) * result.pageSize + result.items.length} of {result.total}</span>
            <div className="actions">
              <button aria-label="Previous page" disabled={page === 1} onClick={() => setPage(page - 1)}><ChevronLeft /></button>
              <button aria-label="Next page" disabled={page * result.pageSize >= result.total} onClick={() => setPage(page + 1)}><ChevronRight /></button>
            </div>
          </div>
        </>}
    </div>
    {action && <UserDialog action={action} close={() => setAction(undefined)} saved={message => {
      setAction(undefined)
      setFeedback(message)
      refresh()
    }} />}
  </section>
}
