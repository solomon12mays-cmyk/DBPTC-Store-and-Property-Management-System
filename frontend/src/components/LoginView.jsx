import { useState } from 'react'
import { apiRequest } from '../api/client'
import { useI18n } from '../i18n/I18nContext'
import { ROLES } from '../utils/formatters'
import { LanguageSwitcher } from './LanguageSwitcher'
import { BrandLogoIcon } from './NavIcons'
import { FeedbackBanner, StatusBadge } from './UiPrimitives'

export function LoginView({ health, lockStatus, onLoginSuccess }) {
  const { t, tRole, tStatus } = useI18n()
  const [mode, setMode] = useState('login')
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [resetUsername, setResetUsername] = useState('')
  const [resetRole, setResetRole] = useState('STORE_OFFICER')
  const [fatherName, setFatherName] = useState('')
  const [loading, setLoading] = useState(false)
  const [feedback, setFeedback] = useState(null)

  async function handleLogin(e) {
    e.preventDefault()
    setLoading(true)
    setFeedback(null)
    try {
      const auth = await apiRequest('/api/auth/login', {
        method: 'POST',
        body: { username, password },
      })
      onLoginSuccess(auth)
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    } finally {
      setLoading(false)
    }
  }

  async function handlePasswordReset(e) {
    e.preventDefault()
    setLoading(true)
    setFeedback(null)
    try {
      const res = await apiRequest('/api/auth/password-reset-requests', {
        method: 'POST',
        body: {
          username: resetUsername,
          role: resetRole,
          fatherName,
        },
      })
      setFeedback({
        type: 'success',
        message: t('resetSubmittedMsg', { id: res.id, status: tStatus(res.status) }),
      })
      setResetUsername('')
      setFatherName('')
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="auth-page">
      <div className="auth-card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
          <LanguageSwitcher compact />
          <StatusBadge value={health?.status || 'Checking'} />
        </div>

        <div style={{ display: 'flex', alignItems: 'center', gap: 12, marginBottom: 14 }}>
          <span className="brand-badge">
            <BrandLogoIcon size={22} />
          </span>
          <div>
            <h1 style={{ margin: 0, fontSize: 20 }}>{t('brandTitle')}</h1>
            <div className="muted">{t('loginSubtitle')}</div>
          </div>
        </div>

        {lockStatus?.fullSystemLocked && (
          <div className="banner banner-error" role="alert">
            <span>{t('fullSystemLockedBanner')}</span>
          </div>
        )}

        <FeedbackBanner feedback={feedback} onDismiss={() => setFeedback(null)} />

        {mode === 'login' ? (
          <form onSubmit={handleLogin} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
            <div className="field">
              <label htmlFor="login-username">{t('username')}</label>
              <input
                id="login-username"
                value={username}
                onChange={(e) => setUsername(e.target.value)}
                placeholder={t('usernamePlaceholder')}
                required
              />
            </div>
            <div className="field">
              <label htmlFor="login-password">{t('password')}</label>
              <input
                id="login-password"
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                placeholder={t('passwordPlaceholder')}
                required
              />
            </div>
            <button type="submit" className="btn" disabled={loading}>
              {loading ? t('signingIn') : t('signIn')}
            </button>
            <button
              type="button"
              className="btn btn-secondary"
              onClick={() => {
                setMode('reset')
                setFeedback(null)
              }}
            >
              {t('forgotPassword')}
            </button>
          </form>
        ) : (
          <form onSubmit={handlePasswordReset} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
            <div className="field">
              <label htmlFor="reset-username">{t('username')}</label>
              <input
                id="reset-username"
                value={resetUsername}
                onChange={(e) => setResetUsername(e.target.value)}
                required
              />
            </div>
            <div className="field">
              <label htmlFor="reset-role">{t('institutionalRole')}</label>
              <select id="reset-role" value={resetRole} onChange={(e) => setResetRole(e.target.value)}>
                {ROLES.map((r) => (
                  <option key={r} value={r}>
                    {tRole(r)} ({r})
                  </option>
                ))}
              </select>
            </div>
            <div className="field">
              <label htmlFor="reset-father">{t('fatherNameVerify')}</label>
              <input
                id="reset-father"
                value={fatherName}
                onChange={(e) => setFatherName(e.target.value)}
                required
              />
            </div>
            <button type="submit" className="btn" disabled={loading}>
              {loading ? t('submitting') : t('submitResetRequest')}
            </button>
            <button
              type="button"
              className="btn btn-secondary"
              onClick={() => {
                setMode('login')
                setFeedback(null)
              }}
            >
              {t('backToSignIn')}
            </button>
          </form>
        )}

        <div className="muted" style={{ marginTop: 16 }}>
          API: <code>/api/*</code> · DB: {tStatus(health?.database || '-')} ·{' '}
          <a href="http://localhost:5207/swagger/index.html" target="_blank" rel="noreferrer">
            {t('swaggerUi')}
          </a>
        </div>
      </div>
    </div>
  )
}
