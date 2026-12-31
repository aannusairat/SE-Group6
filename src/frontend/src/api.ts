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
  404: 'Record not found. It may have been opened from an old link.',
  409: 'Email already in use.',
  429: 'Too many attempts. Try again in a minute.',
}

const problems: Record<string, string> = {
  'urn:mms:current-password': 'Current password is incorrect.',
  'urn:mms:own-password': 'Change your own password under My account.',
  'urn:mms:account-state': 'The account already has this status. Refresh the account.',
  'urn:mms:tag-exhausted': 'No further asset tags are available.',
  'urn:mms:stale-version': 'This record changed after you opened it.',
  'urn:mms:submission-conflict': 'This submission ID belongs to a different request. Check your history.',
  'urn:mms:request-reviewed': 'Another review already resolved this request. Check the latest decision.',
  'urn:mms:request-pending': 'This request is already pending. Check the latest status.',
  'urn:mms:request-not-approved': 'Only an approved request can have a work order. Check the latest status.',
  'urn:mms:order-exists': 'This request already has a work order. Check the latest status.',
  'urn:mms:order-status': 'The work order status no longer allows this action. Check the latest status.',
  'urn:mms:technician-unavailable': 'This technician cannot take the work order now. Choose another active technician.',
  'urn:mms:schedule-inactive': 'This schedule is inactive. Activate it before you create a work order.',
  'urn:mms:occurrence-exists': 'This due date already has a work order. Choose another next due date.',
  'urn:mms:insufficient-stock': 'There is not enough stock for the quantity you entered. Nothing was saved. Check the available quantities.',
  'urn:mms:stale-part-version': 'A spare part changed after the inventory was loaded. Nothing was saved. Check the available quantities, then complete the work again.',
  'urn:mms:part-quantity': 'Choose each spare part once and enter a positive quantity.',
  'urn:mms:downtime': 'Check the shutdown times. The end must follow the start and must not be in the future.',
  'urn:mms:open-assignments': 'This technician still has open work orders. Ask a supervisor to reassign them first.',
  'urn:mms:server-clock': 'The server clock is behind the last recorded change. Ask an administrator to check it.',
  'urn:mms:last-administrator': 'Keep at least one active administrator. Assign another administrator first.',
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
  if (response.ok) return response

  const type: string | undefined = [400, 409].includes(response.status)
    ? (await response.json().catch(() => null))?.type : undefined
  const known = type ? problems[type] : undefined
  throw new ApiError(response.status, known ?? messages[response.status] ?? 'The service is unavailable. Try again.',
    known ? type : undefined)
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
