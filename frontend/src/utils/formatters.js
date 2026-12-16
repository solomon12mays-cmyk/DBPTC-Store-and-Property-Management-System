export const ROLES = [
  'STREAM',
  'SHOP_ASSISTANT',
  'DEPARTMENT_HEAD',
  'DEAN',
  'FINANCE_OFFICER',
  'STORE_OFFICER',
  'TECHNICAL_COMMITTEE',
  'SYSTEM_ADMIN',
]

export function countWords(text) {
  return String(text || '')
    .trim()
    .split(/[\s\u1361]+/)
    .filter(Boolean).length
}

export function formatDateTime(value, lang = 'en') {
  if (!value) return '-'
  try {
    return new Date(value).toLocaleString(lang === 'am' ? 'am-ET' : undefined)
  } catch {
    return String(value)
  }
}

export function matchesSearch(query, ...fields) {
  const q = String(query ?? '').trim().toLowerCase()
  if (!q) return true
  return fields.some((val) => {
    if (val === null || val === undefined) return false
    if (Array.isArray(val)) return val.some((sub) => String(sub ?? '').toLowerCase().includes(q))
    return String(val).toLowerCase().includes(q)
  })
}

const STATUS_BUCKETS = {
  PENDING: ['PENDING', 'PENDING_APPROVAL', 'SUBMITTED', 'UNDER_REVIEW', 'DEPT_HEAD_REVIEWED', 'CONSOLIDATED', 'REQUESTED', 'EVALUATED'],
  APPROVED: ['APPROVED', 'DEAN_APPROVED', 'FINANCE_VERIFIED', 'FINANCE_AUTHORIZED', 'ISSUANCE_AUTHORIZED', 'ACCEPTED', 'EXECUTED', 'COMPLETED', 'FULFILLED'],
  REJECTED: ['REJECTED', 'DEAN_REJECTED', 'CANCELLED', 'BLOCKED'],
}

export function matchesStatus(statusFilter, ...values) {
  const target = String(statusFilter ?? 'ALL').trim().toUpperCase()
  if (!target || target === 'ALL') return true
  const normalized = values
    .flatMap((v) => (Array.isArray(v) ? v : [v]))
    .filter((v) => v !== null && v !== undefined && v !== '')
    .map((v) => String(v).trim().toUpperCase())
  if (normalized.length === 0) return false
  if (normalized.includes(target)) return true
  const bucket = STATUS_BUCKETS[target]
  return Boolean(bucket && normalized.some((val) => bucket.includes(val)))
}
