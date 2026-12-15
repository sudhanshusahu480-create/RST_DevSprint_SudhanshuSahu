import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { createApi } from '../services/api'
import type { Session, User } from '../types/api'
import { AuthContext } from './Auth'

export default function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session>()
  const [notice, setNotice] = useState('')
  const logout = useCallback((message = '') => {
    setSession(undefined)
    setNotice(message)
  }, [])
  const token = session?.accessToken
  const api = useMemo(() => createApi(token, () => {
    setSession(current => current?.accessToken === token ? undefined : current)
    setNotice('Your session ended. Sign in again.')
  }), [token])
  useEffect(() => {
    if (!session) return
    const timer = window.setTimeout(() => logout('Your session expired. Sign in again.'),
      Date.parse(session.expiresAtUtc) - Date.now())
    const check = () => { void api.me().catch(() => undefined) }
    window.addEventListener('focus', check)
    return () => {
      clearTimeout(timer)
      window.removeEventListener('focus', check)
    }
  }, [session, api, logout])

  async function login(email: string, password: string) {
    const result = await api.login(email, password)
    setNotice('')
    setSession(result)
  }
  function sync(user: User) {
    if (!session || session.user.id !== user.id) return
    if (!user.isActive || session.user.role !== user.role) logout('Your access changed. Sign in again.')
    else setSession({ ...session, user })
  }
  return <AuthContext.Provider value={{ user: session?.user, notice, login, logout, sync, api }}>
    {children}
  </AuthContext.Provider>
}
