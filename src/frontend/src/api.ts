export const roles = ['Administrator', 'Supervisor', 'Technician'] as const

export interface User {
  version: number
  userId: number
  fullName: string
  email: string
  role: typeof roles[number]
  isActive: boolean
  phoneNumber: string | null
  specialization: string | null
  createdAt: string | null
  lastLoginAt: string | null
}

export class ApiError extends Error {
  constructor(readonly status: number, message: string, readonly type?: string) {
    super(message)
  }
}

const messages: Record<number, string> = {
  400: 'Check the fields. Required text must be visible and within the length limit.',
  401: 'Your session has ended. Sign in again.',
  403: 'You do not have access to this page.',
  404: 'Record not found. Refresh the page.',
  409: 'Email already in use.',
  429: 'Too many attempts. Try again in a minute.',
}

async function send(path: string, options: RequestInit) {
  const response = await fetch('/api/' + path, {
    ...options,
    credentials: 'same-origin',
    cache: 'no-store',
    signal: options.signal
      ? AbortSignal.any([options.signal, AbortSignal.timeout(15000)])
      : AbortSignal.timeout(15000),
  })
  if (!response.ok) {
    const status = response.status
    if (status === 409 || status === 400) {
      const problem = await response.json()
      if (problem.type === 'urn:mms:current-password')
        throw new ApiError(status, 'Current password is incorrect.', problem.type)
      if (problem.type === 'urn:mms:own-password')
        throw new ApiError(status, 'Change your own password under My account.', problem.type)
      if (problem.type === 'urn:mms:account-state')
        throw new ApiError(status, 'The account already has this status. Refresh the account.', problem.type)
      if (problem.type === 'urn:mms:tag-exhausted')
        throw new ApiError(status, 'No further asset tags are available.', problem.type)
      if (problem.type === 'urn:mms:stale-version')
        throw new ApiError(status, 'This record changed. Refresh to compare it with your draft.', problem.type)
      if (problem.type === 'urn:mms:submission-conflict')
        throw new ApiError(status, 'This submission ID belongs to a different request. Check your history.', problem.type)
      if (problem.type === 'urn:mms:request-reviewed')
        throw new ApiError(status, 'Another review already resolved this request. Check the latest decision.')
      if (problem.type === 'urn:mms:request-pending')
        throw new ApiError(status, 'This request is already pending. Check the latest status.')
      if (problem.type === 'urn:mms:server-clock')
        throw new ApiError(status, 'The server clock is behind the last recorded change. Ask an administrator to check it.', problem.type)
      if (problem.type === 'urn:mms:last-administrator')
        throw new ApiError(status, 'Keep at least one active administrator. Assign another administrator first.')
    }
    const message = messages[status] ?? 'The service is unavailable. Try again.'
    throw new ApiError(status, message)
  }
  return response
}

export async function api<T>(path: string, method: 'GET' | 'POST' | 'PUT' = 'GET', body?: object, signal?: AbortSignal): Promise<T> {
  const headers = new Headers()
  if (method !== 'GET') {
    const response = await send('auth/csrf', {})
    headers.set('X-CSRF-TOKEN', (await response.json()).token)
  }
  if (body) headers.set('Content-Type', 'application/json')
  const response = await send(path, { method, headers, body: JSON.stringify(body), signal })
  if (response.status === 204) return undefined as T
  return response.json()
}

export function errorMessage(error: unknown) {
  return error instanceof ApiError ? error.message : 'Unable to reach MMS. Check your connection and try again.'
}
