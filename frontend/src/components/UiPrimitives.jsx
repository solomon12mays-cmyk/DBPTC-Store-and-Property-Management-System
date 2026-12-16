import { useI18n } from '../i18n/I18nContext'

export function StatusBadge({ value }) {
  const { tStatus } = useI18n()
  const text = String(value ?? '-')
  const upper = text.toUpperCase()
  let cls = 'badge'
  if (
    upper.includes('ACTIVE') ||
    upper.includes('APPROVED') ||
    upper.includes('CLEARED') ||
    upper.includes('FULFILLED') ||
    upper.includes('HEALTHY') ||
    upper.includes('POSTED') ||
    upper.includes('RETURNED') ||
    upper.includes('ACCEPTED') ||
    upper.includes('SETTLED') ||
    upper.includes('COMPLETED') ||
    upper.includes('AVAILABLE') ||
    upper.includes('YES')
  ) {
    cls = 'badge badge-success'
  } else if (
    upper.includes('REJECT') ||
    upper.includes('LOCK') ||
    upper.includes('BLOCK') ||
    upper.includes('DAMAGE') ||
    upper.includes('LOST') ||
    upper.includes('DEGRADED') ||
    upper.includes('CANCEL') ||
    upper.includes('UNAVAILABLE') ||
    upper.includes(': NO')
  ) {
    cls = 'badge badge-danger'
  } else if (
    upper.includes('PENDING') ||
    upper.includes('SUBMIT') ||
    upper.includes('PARTIAL') ||
    upper.includes('RETURN_FOR') ||
    upper.includes('REVIEW') ||
    upper.includes('MAINTENANCE')
  ) {
    cls = 'badge badge-warn'
  } else if (upper.includes('AUTHORIZED') || upper.includes('VERIFIED') || upper.includes('ISSUED')) {
    cls = 'badge badge-info'
  }
  return <span className={cls}>{tStatus(text)}</span>
}

export function FeedbackBanner({ feedback, onDismiss }) {
  const { t } = useI18n()
  if (!feedback?.message) return null
  const cls =
    feedback.type === 'error'
      ? 'banner banner-error'
      : feedback.type === 'success'
        ? 'banner banner-success'
        : 'banner banner-info'
  return (
    <div className={cls} role="status">
      <span>{feedback.message}</span>
      {onDismiss && (
        <button type="button" className="btn btn-secondary btn-sm" onClick={onDismiss}>
          {t('dismiss')}
        </button>
      )}
    </div>
  )
}

export function SectionCard({ title, actions, children }) {
  return (
    <section className="card">
      {(title || actions) && (
        <div className="card-header">
          {title && <h2 className="card-title">{title}</h2>}
          {actions && <div className="btn-row">{actions}</div>}
        </div>
      )}
      {children}
    </section>
  )
}
