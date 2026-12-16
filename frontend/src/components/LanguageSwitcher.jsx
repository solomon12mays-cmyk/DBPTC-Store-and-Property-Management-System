import { useI18n } from '../i18n/I18nContext'

export function LanguageSwitcher({ compact = false }) {
  const { lang, setLang, t } = useI18n()
  return (
    <div className="lang-switch">
      {!compact && <label htmlFor="lang-select" className="muted">{t('languageLabel')}:</label>}
      <select
        id="lang-select"
        aria-label={t('languageLabel')}
        className="lang-select"
        value={lang}
        onChange={(e) => setLang(e.target.value)}
      >
        <optgroup label="Language / ቋንቋ">
          <option value="en">English</option>
          <option value="am">አማርኛ</option>
        </optgroup>
      </select>
    </div>
  )
}
