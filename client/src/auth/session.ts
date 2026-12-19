import type { AuthResponse, UserProfile } from '../api/types'

/** What survives a page reload. The token is kept until it expires or the user logs out. */
export interface Session {
  token: string
  expiresAt: string
  user: UserProfile
}

const STORAGE_KEY = 'pfm.session'

export function sessionFromResponse(response: AuthResponse): Session {
  return { token: response.accessToken, expiresAt: response.expiresAt, user: response.user }
}

export function isExpired(session: Session, now = Date.now()): boolean {
  const expires = Date.parse(session.expiresAt)
  return Number.isNaN(expires) || expires <= now
}

export function loadSession(storage: Storage = localStorage): Session | null {
  try {
    const raw = storage.getItem(STORAGE_KEY)
    if (!raw) return null
    const session = JSON.parse(raw) as Session
    if (!session?.token || !session.user || isExpired(session)) {
      storage.removeItem(STORAGE_KEY)
      return null
    }
    return session
  } catch {
    storage.removeItem(STORAGE_KEY)
    return null
  }
}

export function saveSession(session: Session | null, storage: Storage = localStorage) {
  if (session) storage.setItem(STORAGE_KEY, JSON.stringify(session))
  else storage.removeItem(STORAGE_KEY)
}
