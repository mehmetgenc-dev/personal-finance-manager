import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { setAccessToken, setSessionEndedHandler } from '../api/client'
import { authApi } from '../api/endpoints'
import type { LoginRequest, RegisterRequest } from '../api/types'
import { AuthContext, type AuthState } from './context'
import { loadSession, saveSession, sessionFromResponse, type Session } from './session'

function initialSession(): Session | null {
  const session = loadSession()
  // Set synchronously so the very first queries already carry the token
  setAccessToken(session?.token ?? null)
  return session
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [session, setSession] = useState<Session | null>(initialSession)
  const [notice, setNotice] = useState<string | null>(null)

  const apply = useCallback(
    (next: Session | null) => {
      setAccessToken(next?.token ?? null)
      saveSession(next)
      setSession(next)
      // Never show one user's cached data to the next one
      queryClient.clear()
    },
    [queryClient],
  )

  const login = useCallback(
    async (request: LoginRequest) => {
      apply(sessionFromResponse(await authApi.login(request)))
      setNotice(null)
    },
    [apply],
  )

  const register = useCallback(
    async (request: RegisterRequest) => {
      apply(sessionFromResponse(await authApi.register(request)))
      setNotice(null)
    },
    [apply],
  )

  const logout = useCallback(() => apply(null), [apply])

  // The API said the token is expired or invalid: end the session once
  useEffect(() => {
    setSessionEndedHandler(() => {
      apply(null)
      setNotice('Your session has ended. Please log in again.')
    })
    return () => setSessionEndedHandler(null)
  }, [apply])

  // Log out exactly when the token expires, even if the app is idle
  useEffect(() => {
    if (!session) return
    const delay = Date.parse(session.expiresAt) - Date.now()
    const timer = window.setTimeout(() => {
      apply(null)
      setNotice('Your session has expired. Please log in again.')
    }, Math.max(0, Math.min(delay, 2 ** 31 - 1)))
    return () => window.clearTimeout(timer)
  }, [session, apply])

  const value = useMemo<AuthState>(
    () => ({ user: session?.user ?? null, notice, login, register, logout }),
    [session, notice, login, register, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
