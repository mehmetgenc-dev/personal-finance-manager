import type { AxiosAdapter } from 'axios'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { http, setAccessToken, setSessionEndedHandler } from './client'
import { ApiError } from './errors'

function respondWith(status: number, data: unknown): AxiosAdapter {
  return async (config) => {
    const response = { status, statusText: '', headers: {}, config, data }
    if (status >= 400) {
      const { AxiosError } = await import('axios')
      throw new AxiosError('failed', 'ERR', config, null, response)
    }
    return response
  }
}

afterEach(() => {
  setAccessToken(null)
  setSessionEndedHandler(null)
})

describe('http client', () => {
  it('sends the bearer token', async () => {
    setAccessToken('abc')
    let sent: string | undefined
    await http.get('/api/x', {
      adapter: async (config) => {
        sent = String(config.headers.get('Authorization'))
        return { status: 200, statusText: '', headers: {}, config, data: {} }
      },
    })
    expect(sent).toBe('Bearer abc')
  })

  it('ends the session once the API rejects the token', async () => {
    const ended = vi.fn()
    setAccessToken('old')
    setSessionEndedHandler(ended)

    const error = await http
      .get('/api/accounts', { adapter: respondWith(401, { error: { code: 'TOKEN_EXPIRED', message: 'expired' } }) })
      .catch((e: unknown) => e)

    expect(error).toBeInstanceOf(ApiError)
    expect(ended).toHaveBeenCalledTimes(1)
  })

  it('does not end the session for a failed login', async () => {
    const ended = vi.fn()
    setSessionEndedHandler(ended)

    await http
      .post('/api/auth/login', {}, { adapter: respondWith(401, { error: { code: 'INVALID_CREDENTIALS', message: 'no' } }) })
      .catch(() => undefined)

    expect(ended).not.toHaveBeenCalled()
  })
})
