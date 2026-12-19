import { describe, expect, it } from 'vitest'
import { demoUser } from '../test/render'
import { isExpired, loadSession, saveSession } from './session'

describe('session storage', () => {
  it('restores a valid session', () => {
    const session = { token: 't', expiresAt: new Date(Date.now() + 60_000).toISOString(), user: demoUser }
    saveSession(session)
    expect(loadSession()).toEqual(session)
  })

  it('drops an expired session', () => {
    saveSession({ token: 't', expiresAt: new Date(Date.now() - 1000).toISOString(), user: demoUser })
    expect(loadSession()).toBeNull()
    expect(localStorage.getItem('pfm.session')).toBeNull()
  })

  it('drops corrupt data', () => {
    localStorage.setItem('pfm.session', '{not json')
    expect(loadSession()).toBeNull()
  })

  it('treats an unreadable expiry as expired', () => {
    expect(isExpired({ token: 't', expiresAt: 'soon', user: demoUser })).toBe(true)
  })
})
