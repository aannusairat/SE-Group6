// Mirrors VisibleText and AccountEmail on the server, which stays the authority.
export const trimText = (value: string) => value.replace(/^\p{White_Space}+|\p{White_Space}+$/gu, '')

const visible = /[^\p{White_Space}\p{Cc}\p{Cf}\p{Cn}\p{M}\u2800\u115F\u1160\u3164\uFFA0]/u
const controls = /\p{Cc}/u
const multilineControls = /[^\P{Cc}\t\n\r]/u
const emailAddress = /^[a-z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?(?:\.[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?)*$/i

export type Rule = (value: string, values: Record<string, string>) => string

export function text(label: string, limit: number, { required = false, multiline = false } = {}): Rule {
  return value => {
    const trimmed = trimText(value)
    if (!trimmed) return required ? 'Enter ' + label + '.' : ''
    if (!visible.test(value) || (multiline ? multilineControls : controls).test(value)) return 'Enter visible text for ' + label + '.'
    return trimmed.length > limit ? 'Use at most ' + limit.toLocaleString('en') + ' characters. This has ' + trimmed.length.toLocaleString('en') + '.' : ''
  }
}

// Mirrors WorkOrder.IsValidCost on the server.
export const cost: Rule = value => {
  const trimmed = trimText(value)
  if (!trimmed) return 'Enter the cost, or 0 if there was none.'
  return /^\d{1,9}(\.\d{1,3})?$/.test(trimmed) ? '' : 'Enter a number from 0 to 999,999,999.999 without separators, with up to 3 decimals.'
}

// Mirrors PreventiveMaintenanceSchedule.IsValidInterval on the server.
export const interval: Rule = value => {
  const trimmed = trimText(value)
  if (!trimmed) return 'Enter the number of days.'
  return /^\d{1,4}$/.test(trimmed) && Number(trimmed) >= 1 && Number(trimmed) <= 3650 ? '' : 'Enter a whole number of days from 1 to 3650.'
}

// Mirrors PreventiveMaintenanceSchedule.IsValidDueDate on the server.
export const dueDate: Rule = value => !value ? 'Enter the next due date.'
  : value >= '2000-01-01' && value <= '2100-12-31' ? '' : 'Use a date from 2000 to 2100.'

export function email(required = true): Rule {
  return value => {
    const trimmed = trimText(value)
    if (!trimmed) return required ? 'Enter an email address.' : ''
    return trimmed.length <= 254 && emailAddress.test(trimmed) ? '' : 'Enter an email address like name@example.com.'
  }
}

export function newPassword(required = true): Rule {
  return value => {
    if (!value) return required ? 'Enter a password.' : ''
    return value.length >= 12 && value.length <= 128 && value.trim() ? '' : 'Use 12–128 characters, not only spaces.'
  }
}
