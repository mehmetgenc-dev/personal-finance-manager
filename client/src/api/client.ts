import axios from 'axios'
import { SESSION_ERROR_CODES, toApiError } from './errors'

/**
 * One axios instance for the whole app:
 *  - adds "Authorization: Bearer <token>" when a token is set
 *  - turns every failure into an ApiError
 *  - reports an expired/invalid session once, so the app can log out
 */
export const http = axios.create({
  baseURL: import.meta.env.VITE_API_URL || '',
  headers: { 'Content-Type': 'application/json' },
  timeout: 20000,
})

let accessToken: string | null = null
let onSessionEnded: (() => void) | null = null

export function setAccessToken(token: string | null) {
  accessToken = token
}

export function setSessionEndedHandler(handler: (() => void) | null) {
  onSessionEnded = handler
}

http.interceptors.request.use((config) => {
  if (accessToken) {
    config.headers.set('Authorization', `Bearer ${accessToken}`)
  }
  return config
})

http.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    const apiError = toApiError(error)
    if (apiError.status === 401 && accessToken && SESSION_ERROR_CODES.has(apiError.code)) {
      onSessionEnded?.()
    }
    return Promise.reject(apiError)
  },
)
