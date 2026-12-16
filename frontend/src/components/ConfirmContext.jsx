import { createContext, useCallback, useContext, useEffect, useRef, useState } from 'react'
import { useI18n } from '../i18n/I18nContext'

const ConfirmContext = createContext(null)

export function ConfirmProvider({ children }) {
  const { t } = useI18n()
  const [pending, setPending] = useState(null)
  const resolverRef = useRef(null)

  const closeWith = useCallback((confirmed) => {
    const resolve = resolverRef.current
    resolverRef.current = null
    setPending(null)
    if (resolve) resolve(confirmed)
  }, [])

  const confirmDelete = useCallback((options = {}) => {
    if (resolverRef.current) {
      resolverRef.current(false)
    }
    return new Promise((resolve) => {
      resolverRef.current = resolve
      setPending({
        title: options.title || null,
        message: options.message || null,
        targetLabel: options.targetLabel || '',
      })
    })
  }, [])

  useEffect(() => {
    if (!pending) return undefined
    const onKeyDown = (e) => {
      if (e.key === 'Escape') {
        closeWith(false)
      }
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [pending, closeWith])

  return (
    <ConfirmContext.Provider value={{ confirmDelete, isConfirmOpen: Boolean(pending) }}>
      {children}
      {pending && (
        <div
          className="confirm-backdrop"
          role="presentation"
          onClick={(e) => {
            if (e.target === e.currentTarget) closeWith(false)
          }}
        >
          <div className="confirm-card" role="alertdialog" aria-modal="true" aria-labelledby="confirm-dialog-title">
            <div className="confirm-header">
              <span className="confirm-icon-wrap" aria-hidden="true">
                <svg
                  width="22"
                  height="22"
                  viewBox="0 0 24 24"
                  fill="none"
                  stroke="currentColor"
                  strokeWidth="2"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                >
                  <path d="M3 6h18" />
                  <path d="M8 6V4a1 1 0 0 1 1-1h6a1 1 0 0 1 1 1v2" />
                  <path d="M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6" />
                  <path d="M10 11v6" />
                  <path d="M14 11v6" />
                </svg>
              </span>
              <div>
                <h2 id="confirm-dialog-title" className="confirm-title">
                  {pending.title || t('confirmDeleteTitle')}
                </h2>
                {pending.targetLabel && <div className="confirm-target">{pending.targetLabel}</div>}
              </div>
            </div>

            <p className="confirm-message">{pending.message || t('confirmDeleteMessage')}</p>

            <div className="confirm-actions">
              <button type="button" className="btn btn-secondary" onClick={() => closeWith(false)}>
                {t('cancel')}
              </button>
              <button type="button" className="btn btn-danger" autoFocus onClick={() => closeWith(true)}>
                {t('confirmYesBtn')}
              </button>
            </div>
          </div>
        </div>
      )}
    </ConfirmContext.Provider>
  )
}

export function useConfirm() {
  const ctx = useContext(ConfirmContext)
  if (!ctx) {
    throw new Error('useConfirm must be used inside ConfirmProvider')
  }
  return ctx
}
