import { useRef, useState } from 'react'
import { apiRequest } from '../api/client'
import { useConfirm } from '../components/ConfirmContext'
import { FeedbackBanner, SectionCard, StatusBadge } from '../components/UiPrimitives'
import { useI18n } from '../i18n/I18nContext'

function getInitials(fullName, username) {
  const source = (fullName || username || 'U').trim()
  const parts = source.split(/\s+/).filter(Boolean)
  if (parts.length >= 2) {
    return `${parts[0][0]}${parts[1][0]}`.toUpperCase()
  }
  return source.slice(0, 2).toUpperCase()
}

function resizeImageToDataUrl(file, size = 256) {
  return new Promise((resolve, reject) => {
    const reader = new FileReader()
    reader.onerror = () => reject(new Error('Failed to read image file.'))
    reader.onload = () => {
      const img = new Image()
      img.onerror = () => reject(new Error('Invalid image format.'))
      img.onload = () => {
        const srcW = img.width || 1
        const srcH = img.height || 1
        const cropSide = Math.min(srcW, srcH)
        const sx = Math.floor((srcW - cropSide) / 2)
        const sy = Math.floor((srcH - cropSide) / 2)
        const outSize = Math.min(size, cropSide)

        const canvas = document.createElement('canvas')
        canvas.width = outSize
        canvas.height = outSize
        const ctx = canvas.getContext('2d')
        if (!ctx) {
          resolve(reader.result)
          return
        }
        ctx.drawImage(img, sx, sy, cropSide, cropSide, 0, 0, outSize, outSize)
        resolve(canvas.toDataURL('image/jpeg', 0.88))
      }
      img.src = reader.result
    }
    reader.readAsDataURL(file)
  })
}

export function SettingsPage({ user, theme, onThemeChange, avatarUrl, onAvatarChange, onLogout }) {
  const { t, tRole } = useI18n()
  const { confirmDelete } = useConfirm()
  const fileInputRef = useRef(null)

  const [selectedSection, setSelectedSection] = useState('profile')
  const [feedback, setFeedback] = useState(null)
  const [photoBusy, setPhotoBusy] = useState(false)

  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [pwLoading, setPwLoading] = useState(false)

  async function handleFileSelect(e) {
    const file = e.target.files?.[0]
    e.target.value = ''
    if (!file) return

    if (!file.type.startsWith('image/')) {
      setFeedback({ type: 'error', message: t('invalidImageFile') })
      return
    }

    setPhotoBusy(true)
    setFeedback(null)
    try {
      const dataUrl = await resizeImageToDataUrl(file, 256)
      onAvatarChange(dataUrl)
      setFeedback({ type: 'success', message: t('photoUpdatedSuccess') })
    } catch {
      setFeedback({ type: 'error', message: t('invalidImageFile') })
    } finally {
      setPhotoBusy(false)
    }
  }

  async function handleRemovePhoto() {
    const ok = await confirmDelete({ targetLabel: t('removePhoto') })
    if (!ok) return
    onAvatarChange(null)
    setFeedback({ type: 'success', message: t('photoRemovedSuccess') })
  }

  async function handlePasswordSubmit(e) {
    e.preventDefault()
    if (newPassword.length < 8) {
      setFeedback({ type: 'error', message: t('passwordTooShortError') })
      return
    }
    if (newPassword !== confirmPassword) {
      setFeedback({ type: 'error', message: t('passwordMismatchError') })
      return
    }

    setPwLoading(true)
    setFeedback(null)
    try {
      await apiRequest('/api/auth/change-password', {
        method: 'POST',
        body: { currentPassword, newPassword },
      })
      setCurrentPassword('')
      setNewPassword('')
      setConfirmPassword('')
      setFeedback({ type: 'success', message: t('passwordUpdatedSuccess') })
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    } finally {
      setPwLoading(false)
    }
  }

  const initials = getInitials(user?.fullName, user?.username)

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
      <div className="muted">{t('settingsSubtitle')}</div>
      <FeedbackBanner feedback={feedback} onDismiss={() => setFeedback(null)} />

      <SectionCard
        title={t('settingsTitle')}
        actions={
          <div className="lang-switch">
            <label htmlFor="settings-section-select" className="muted">{t('settingsSelectLabel')}:</label>
            <select
              id="settings-section-select"
              className="lang-select"
              value={selectedSection}
              onChange={(e) => setSelectedSection(e.target.value)}
            >
              <optgroup label={t('nav_settings')}>
                <option value="profile">{t('profileSection')}</option>
                <option value="appearance">{t('appearanceSection')}</option>
                <option value="password">{t('securitySection')}</option>
                <option value="session">{t('logout')}</option>
              </optgroup>
            </select>
          </div>
        }
      >
        <div style={{ display: 'flex', alignItems: 'center', gap: 16, flexWrap: 'wrap' }}>
          <div className="avatar-circle avatar-lg" aria-label={user?.fullName || user?.username}>
            {avatarUrl ? <img src={avatarUrl} alt={user?.fullName || user?.username} /> : initials}
          </div>
          <div style={{ flex: 1, minWidth: 200 }}>
            <div style={{ fontSize: 16, fontWeight: 700 }}>{user?.fullName}</div>
            <div className="muted" style={{ marginTop: 2 }}>
              @{user?.username} · {tRole(user?.role)}
            </div>
            {(user?.departmentName || user?.streamName) && (
              <div className="muted" style={{ marginTop: 4 }}>
                {[user.departmentName, user.streamName].filter(Boolean).join(' / ')}
              </div>
            )}
          </div>
        </div>
      </SectionCard>

      {selectedSection === 'profile' && (
        <SectionCard title={t('profileSection')}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 16, flexWrap: 'wrap' }}>
            <div className="avatar-circle avatar-lg" aria-label={user?.fullName || user?.username}>
              {avatarUrl ? <img src={avatarUrl} alt={user?.fullName || user?.username} /> : initials}
            </div>
            <div style={{ flex: 1, minWidth: 220 }}>
              <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
                <input
                  ref={fileInputRef}
                  type="file"
                  accept="image/*"
                  onChange={handleFileSelect}
                  style={{ display: 'none' }}
                />
                <button
                  type="button"
                  className="btn btn-primary btn-sm"
                  disabled={photoBusy}
                  onClick={() => fileInputRef.current?.click()}
                >
                  {t('uploadPhoto')}
                </button>
                {avatarUrl && (
                  <button
                    type="button"
                    className="btn btn-secondary btn-sm"
                    disabled={photoBusy}
                    onClick={handleRemovePhoto}
                  >
                    {t('removePhoto')}
                  </button>
                )}
              </div>
              <div className="muted" style={{ marginTop: 8 }}>{t('photoHint')}</div>
            </div>
          </div>
        </SectionCard>
      )}

      {selectedSection === 'appearance' && (
        <SectionCard
          title={t('appearanceSection')}
          actions={
            <StatusBadge
              value={theme === 'dark' ? t('nightMode') : t('lightMode')}
              tone={theme === 'dark' ? 'info' : 'success'}
            />
          }
        >
          <p className="muted" style={{ marginTop: 0 }}>{t('appearanceHint')}</p>
          <div className="field" style={{ maxWidth: 320, marginTop: 12 }}>
            <label htmlFor="theme-select">{t('themeActive')}</label>
            <select
              id="theme-select"
              value={theme}
              onChange={(e) => onThemeChange(e.target.value)}
            >
              <optgroup label={t('appearanceSection')}>
                <option value="light">☀ {t('lightMode')}</option>
                <option value="dark">🌙 {t('nightMode')}</option>
              </optgroup>
            </select>
          </div>
        </SectionCard>
      )}

      {selectedSection === 'password' && (
        <SectionCard title={t('securitySection')}>
          <form onSubmit={handlePasswordSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 12, maxWidth: 420 }}>
            <div className="field">
              <label>{t('currentPasswordLabel')}</label>
              <input
                type="password"
                value={currentPassword}
                onChange={(e) => setCurrentPassword(e.target.value)}
                required
              />
            </div>
            <div className="field">
              <label>{t('newPasswordLabel')}</label>
              <input
                type="password"
                minLength={8}
                value={newPassword}
                onChange={(e) => setNewPassword(e.target.value)}
                required
              />
            </div>
            <div className="field">
              <label>{t('confirmPasswordLabel')}</label>
              <input
                type="password"
                minLength={8}
                value={confirmPassword}
                onChange={(e) => setConfirmPassword(e.target.value)}
                required
              />
            </div>
            <div>
              <button type="submit" className="btn btn-primary" disabled={pwLoading}>
                {pwLoading ? t('updating') : t('updatePasswordBtn')}
              </button>
            </div>
          </form>
        </SectionCard>
      )}

      {selectedSection === 'session' && (
        <SectionCard title={t('sessionSection')}>
          <p className="muted" style={{ marginTop: 0 }}>{t('sessionHint')}</p>
          <div style={{ marginTop: 16 }}>
            <button type="button" className="btn btn-danger" onClick={onLogout}>
              {t('logout')}
            </button>
          </div>
        </SectionCard>
      )}
    </div>
  )
}
