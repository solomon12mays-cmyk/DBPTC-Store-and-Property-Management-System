import { useState } from 'react'
import { apiRequest } from '../api/client'
import { useI18n } from '../i18n/I18nContext'
import { LanguageSwitcher } from './LanguageSwitcher'
import { FeedbackBanner, SectionCard } from './UiPrimitives'

export function ChangePasswordView({ forced, onPasswordChanged, onCancel, onLogout }) {
  const { t } = useI18n()
  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [loading, setLoading] = useState(false)
  const [feedback, setFeedback] = useState(null)

  async function handleSubmit(e) {
    e.preventDefault()
    if (newPassword !== confirmPassword) {
      setFeedback({ type: 'error', message: t('passwordMismatch') })
      return
    }
    setLoading(true)
    setFeedback(null)
    try {
      await apiRequest('/api/auth/change-password', {
        method: 'POST',
        body: { currentPassword, newPassword },
      })
      onPasswordChanged()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    } finally {
      setLoading(false)
    }
  }

  return (
    <div style={{ maxWidth: 520, margin: '32px auto', padding: '0 16px' }}>
      <div style={{ display: 'flex', justifyContent: 'flex-end', marginBottom: 10 }}>
        <LanguageSwitcher compact />
      </div>
      <SectionCard
        title={forced ? t('passwordChangeRequired') : t('changePassword')}
        actions={
          forced && onLogout ? (
            <button type="button" className="btn btn-secondary btn-sm" onClick={onLogout}>
              {t('logout')}
            </button>
          ) : null
        }
      >
        {forced && (
          <div className="banner banner-info">
            {t('forcedPasswordNotice')}
          </div>
        )}
        <FeedbackBanner feedback={feedback} onDismiss={() => setFeedback(null)} />
        <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div className="field">
            <label>{t('currentPassword')}</label>
            <input
              type="password"
              value={currentPassword}
              onChange={(e) => setCurrentPassword(e.target.value)}
              required
            />
          </div>
          <div className="field">
            <label>{t('newPasswordMin')}</label>
            <input
              type="password"
              minLength={8}
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
              required
            />
          </div>
          <div className="field">
            <label>{t('confirmNewPassword')}</label>
            <input
              type="password"
              minLength={8}
              value={confirmPassword}
              onChange={(e) => setConfirmPassword(e.target.value)}
              required
            />
          </div>
          <div className="btn-row">
            <button type="submit" className="btn" disabled={loading}>
              {loading ? t('updating') : t('updatePassword')}
            </button>
            {!forced && onCancel && (
              <button type="button" className="btn btn-secondary" onClick={onCancel}>
                {t('cancel')}
              </button>
            )}
          </div>
        </form>
      </SectionCard>
    </div>
  )
}
