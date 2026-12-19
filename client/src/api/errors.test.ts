import { AxiosError, AxiosHeaders } from 'axios'
import { describe, expect, it } from 'vitest'
import { ApiError, toApiError } from './errors'

function axiosError(status: number | null, data?: unknown) {
  const config = { headers: new AxiosHeaders() }
  const response = status === null ? undefined : { status, statusText: '', headers: {}, config, data }
  return new AxiosError('Request failed', 'ERR', config, null, response)
}

describe('toApiError', () => {
  it('reads the API error body', () => {
    const error = toApiError(axiosError(422, { error: { code: 'INSUFFICIENT_FUNDS', message: 'Not enough money.', traceId: 't-1' } }))
    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 422, code: 'INSUFFICIENT_FUNDS', message: 'Not enough money.', traceId: 't-1' })
  })

  it('explains a network failure', () => {
    expect(toApiError(axiosError(null))).toMatchObject({ status: 0, code: 'NETWORK_ERROR' })
  })

  it('handles an unexpected body', () => {
    expect(toApiError(axiosError(502, '<html>Bad gateway</html>'))).toMatchObject({ status: 502, code: 'HTTP_502' })
  })
})
