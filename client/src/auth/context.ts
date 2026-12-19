import { createContext, useContext } from 'react'
import type { LoginRequest, RegisterRequest, UserProfile } from '../api/types'

export interface AuthState {
  user: UserProfile | null
  /** Why the user was sent back to the login page, if it was not their choice. */
  notice: string | null
  login: (request: LoginRequest) => Promise<void>
  register: (request: RegisterRequest) => Promise<void>
  logout: () => void
}

export const AuthContext = createContext<AuthState | null>(null)

export function useAuth(): AuthState {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used inside <AuthProvider>')
  return context
}
