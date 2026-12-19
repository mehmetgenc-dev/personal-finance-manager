import { isAxiosError } from 'axios'

/** The API's error body: { error: { code, message, traceId } }. */
export interface ApiErrorBody {
  error: { code: string; message: string; traceId?: string }
}

/** Any failed request, normalized so screens only deal with one shape. */
export class ApiError extends Error {
  readonly status: number
  readonly code: string
  readonly traceId?: string

  constructor(status: number, code: string, message: string, traceId?: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.code = code
    this.traceId = traceId
  }
}

function isErrorBody(data: unknown): data is ApiErrorBody {
  if (typeof data !== 'object' || data === null || !('error' in data)) return false
  const error = (data as { error: unknown }).error
  return (
    typeof error === 'object' &&
    error !== null &&
    typeof (error as { code?: unknown }).code === 'string' &&
    typeof (error as { message?: unknown }).message === 'string'
  )
}

export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) return error

  if (isAxiosError(error)) {
    const status = error.response?.status ?? 0
    const data: unknown = error.response?.data
    if (isErrorBody(data)) {
      return new ApiError(status, data.error.code, data.error.message, data.error.traceId)
    }
    if (!error.response) {
      return new ApiError(0, 'NETWORK_ERROR', 'The server cannot be reached. Is the API running?')
    }
    return new ApiError(status, 'HTTP_' + status, error.message)
  }

  return new ApiError(0, 'UNKNOWN', error instanceof Error ? error.message : 'Something went wrong.')
}

/** 401 codes that mean "the stored token is no good: log in again". */
export const SESSION_ERROR_CODES = new Set(['UNAUTHORIZED', 'INVALID_TOKEN', 'TOKEN_EXPIRED'])
