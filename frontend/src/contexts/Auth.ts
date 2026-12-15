import { createContext, useContext } from 'react'
import type { createApi } from '../services/api'
import type { User } from '../types/api'

interface Auth {
  user?: User
  notice: string
  api: ReturnType<typeof createApi>
  login: (email: string, password: string) => Promise<void>
  logout: (message?: string) => void
  sync: (user: User) => void
}
export const AuthContext = createContext<Auth | null>(null)
export function useAuth() {
  const auth = useContext(AuthContext)
  if (!auth) throw new Error('Missing authentication provider')
  return auth
}
