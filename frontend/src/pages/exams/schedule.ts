export const timezone = Intl.DateTimeFormat().resolvedOptions().timeZone

export function formatSchedule(value: string) {
  return new Date(value).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' })
}

export function localInput(value?: string) {
  if (!value) return ''
  const date = new Date(value)
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60000)
  return local.toISOString().slice(0, 16)
}

export function utcInput(value: string, previous?: string) {
  if (previous && value === localInput(previous)) return previous
  const date = new Date(value)
  if (!Number.isFinite(date.getTime()) || localInput(date.toISOString()) !== value)
    throw new Error('Choose a valid local date and time.')
  return date.toISOString()
}
