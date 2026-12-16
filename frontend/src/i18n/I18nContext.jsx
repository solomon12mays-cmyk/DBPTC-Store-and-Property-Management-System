import { createContext, useContext, useEffect, useMemo, useState } from 'react'
import { ROLE_LABELS, STATUS_LABELS, TRANSLATIONS, WORKFLOW_STEP_LABELS } from './translations'

const LANG_STORAGE_KEY = 'dbptc_spms_lang'

const I18nContext = createContext(null)

function getInitialLang() {
  try {
    const saved = localStorage.getItem(LANG_STORAGE_KEY)
    return saved === 'am' ? 'am' : 'en'
  } catch {
    return 'en'
  }
}

export function I18nProvider({ children }) {
  const [lang, setLangState] = useState(getInitialLang)

  useEffect(() => {
    try {
      localStorage.setItem(LANG_STORAGE_KEY, lang)
    } catch {
      // ignore storage failure
    }
    document.documentElement.lang = lang
    document.title = TRANSLATIONS[lang].appTitle
  }, [lang])

  useEffect(() => {
    const onStorage = (e) => {
      if (e.key === LANG_STORAGE_KEY && (e.newValue === 'en' || e.newValue === 'am')) {
        setLangState(e.newValue)
      }
    }
    window.addEventListener('storage', onStorage)
    return () => window.removeEventListener('storage', onStorage)
  }, [])

  const value = useMemo(() => {
    const dict = TRANSLATIONS[lang] || TRANSLATIONS.en
    const t = (key, vars = null) => {
      let text = dict[key] ?? TRANSLATIONS.en[key] ?? key
      if (vars) {
        Object.entries(vars).forEach(([k, v]) => {
          text = text.replace(`{${k}}`, String(v))
        })
      }
      return text
    }
    const tRole = (role) => ROLE_LABELS[lang]?.[role] ?? role
    const tStatus = (status) => {
      const raw = String(status ?? '-')
      if (lang === 'am') {
        return STATUS_LABELS.am[raw] ?? STATUS_LABELS.am[raw.toUpperCase()] ?? raw
      }
      return raw
    }
    const tWorkflowStep = (stepKey, fallbackName) => {
      if (lang === 'am') {
        return WORKFLOW_STEP_LABELS.am[stepKey] ?? fallbackName ?? stepKey
      }
      return fallbackName ?? stepKey
    }

    return {
      lang,
      setLang: (next) => setLangState(next === 'am' ? 'am' : 'en'),
      t,
      tRole,
      tStatus,
      tWorkflowStep,
    }
  }, [lang])

  return <I18nContext.Provider value={value}>{children}</I18nContext.Provider>
}

export function useI18n() {
  const ctx = useContext(I18nContext)
  if (!ctx) {
    throw new Error('useI18n must be used inside I18nProvider')
  }
  return ctx
}

export function LanguageSwitcher({ compact = false }) {
  const { lang, setLang, t } = useI18n()
  return (
    <div className="lang-switch" role="group" aria-label={t('languageLabel')}>
      {!compact && <span className="muted">{t('languageLabel')}:</span>}
      <button
        type="button"
        className={`lang-btn ${lang === 'en' ? 'active' : ''}`}
        onClick={() => setLang('en')}
      >
        English
      </button>
      <button
        type="button"
        className={`lang-btn ${lang === 'am' ? 'active' : ''}`}
        onClick={() => setLang('am')}
      >
        አማርኛ
      </button>
    </div>
  )
}
