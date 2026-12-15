export const roles = ['Administrator', 'Examiner', 'Student'] as const
export type Role = typeof roles[number]
export interface Profile {
  email: string
  displayName: string
  role: Role
}
export interface User extends Profile {
  id: number
  isActive: boolean
  createdAtUtc: string
}
export interface Session {
  accessToken: string
  expiresAtUtc: string
  user: User
}
export interface UserPage {
  items: User[]
  total: number
  page: number
  pageSize: number
}
