import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { apiRequest, loadAuthSession, saveAuthSession } from './api/client'
import { ChangePasswordView } from './components/ChangePasswordView'
import { useConfirm } from './components/ConfirmContext'
import { LanguageSwitcher } from './components/LanguageSwitcher'
import { LoginView } from './components/LoginView'
import { BrandLogoIcon, MenuHamburgerIcon, NavIcon, RefreshIcon, SidebarCloseIcon } from './components/NavIcons'
import { StatusBadge } from './components/UiPrimitives'
import { useI18n } from './i18n/I18nContext'
import { AdminPage } from './pages/AdminPage'
import { AssetsWorkshopAndCommitteePage } from './pages/AssetsWorkshopAndCommitteePage'
import { DashboardPage } from './pages/DashboardPage'
import { DepartmentsAndStreamsPage } from './pages/DepartmentsAndStreamsPage'
import { PlanningAndReportsPage } from './pages/PlanningAndReportsPage'
import { RequisitionsAndPurchasesPage } from './pages/RequisitionsAndPurchasesPage'
import { SettingsPage } from './pages/SettingsPage'
import { StoreAndShelvesPage } from './pages/StoreAndShelvesPage'

const THEME_STORAGE_KEY = 'dbptc_spms_theme'

function loadInitialTheme() {
  try {
    const saved = localStorage.getItem(THEME_STORAGE_KEY)
    return saved === 'dark' ? 'dark' : 'light'
  } catch {
    return 'light'
  }
}

function getAvatarStorageKey(userId) {
  return `dbptc_spms_avatar_${userId}`
}

function loadUserAvatar(userId) {
  if (!userId) return null
  try {
    return localStorage.getItem(getAvatarStorageKey(userId)) || null
  } catch {
    return null
  }
}

function getUserInitials(fullName, username) {
  const source = (fullName || username || 'U').trim()
  const parts = source.split(/\s+/).filter(Boolean)
  if (parts.length >= 2) {
    return `${parts[0][0]}${parts[1][0]}`.toUpperCase()
  }
  return source.slice(0, 2).toUpperCase()
}

export default function App() {
  const { t, tRole, tStatus } = useI18n()
  const { isConfirmOpen } = useConfirm()
  const [session, setSession] = useState(() => loadAuthSession())
  const [health, setHealth] = useState(null)
  const [lockStatus, setLockStatus] = useState(null)
  const [activeNav, setActiveNav] = useState('dashboard')
  const [headerSearch, setHeaderSearch] = useState('')
  const [statusFilter, setStatusFilter] = useState('ALL')
  const [showStatusBar, setShowStatusBar] = useState(true)
  const [unreadCount, setUnreadCount] = useState(0)
  const [theme, setTheme] = useState(loadInitialTheme)
  const [avatarOverrides, setAvatarOverrides] = useState({})
  const [sidebarOpen, setSidebarOpen] = useState(true)
  const [globalRefreshTick, setGlobalRefreshTick] = useState(0)
  const [isRefreshing, setIsRefreshing] = useState(false)
  const contentScrollRef = useRef(null)
  const [scrollState, setScrollState] = useState({ canUp: false, canDown: false })

  const updateScrollState = useCallback(() => {
    const el = contentScrollRef.current
    if (!el) return
    const canUp = el.scrollTop > 4
    const canDown = el.scrollTop + el.clientHeight < el.scrollHeight - 4
    setScrollState((prev) => (prev.canUp === canUp && prev.canDown === canDown ? prev : { canUp, canDown }))
  }, [])

  useEffect(() => {
    document.documentElement.dataset.theme = theme
    try {
      localStorage.setItem(THEME_STORAGE_KEY, theme)
    } catch {
      // ignore storage errors
    }
  }, [theme])

  useEffect(() => {
    const handleAuthExpired = () => {
      setSession(null)
    }
    const refreshLocks = () => {
      apiRequest('/api/system-locks/status', { method: 'GET' }, false)
        .then((ls) => {
          if (ls) setLockStatus(ls)
        })
        .catch(() => {})
    }
    const handleStorage = (e) => {
      if (e.key === THEME_STORAGE_KEY) {
        setTheme(e.newValue === 'dark' ? 'dark' : 'light')
      } else if (e.key && e.key.startsWith('dbptc_spms_avatar_')) {
        const uid = e.key.replace('dbptc_spms_avatar_', '')
        setAvatarOverrides((prev) => ({ ...prev, [uid]: e.newValue || null }))
      }
    }
    window.addEventListener('dbptc:auth-expired', handleAuthExpired)
    window.addEventListener('dbptc:system-locked', refreshLocks)
    window.addEventListener('focus', refreshLocks)
    window.addEventListener('storage', handleStorage)
    const interval = setInterval(refreshLocks, 5000)
    return () => {
      clearInterval(interval)
      window.removeEventListener('dbptc:auth-expired', handleAuthExpired)
      window.removeEventListener('dbptc:system-locked', refreshLocks)
      window.removeEventListener('focus', refreshLocks)
      window.removeEventListener('storage', handleStorage)
    }
  }, [])

  useEffect(() => {
    let active = true
    Promise.all([
      apiRequest('/health', { method: 'GET' }, false).catch(() => ({ status: 'Degraded', database: 'Unreachable' })),
      apiRequest('/api/system-locks/status', { method: 'GET' }, false).catch(() => null),
    ]).then(([h, ls]) => {
      if (!active) return
      setHealth(h)
      if (ls) setLockStatus(ls)
    })
    return () => {
      active = false
    }
  }, [])

  useEffect(() => {
    if (!session?.accessToken) return
    apiRequest('/api/auth/me')
      .then((user) => {
        setSession((prev) => {
          if (!prev) return prev
          const updated = { ...prev, user, mustChangePassword: user.mustChangePassword }
          saveAuthSession(updated)
          return updated
        })
      })
      .catch((err) => {
        if (err?.status === 401) {
          saveAuthSession(null)
          setSession(null)
        }
      })
  }, [session?.accessToken])

  const user = session?.user
  const mustChangePassword = Boolean(session?.mustChangePassword || user?.mustChangePassword)

  const navItems = useMemo(() => {
    if (!user) return []
    const role = user.role
    const items = [{ id: 'dashboard', label: t('nav_dashboard') }]
    if (role === 'SYSTEM_ADMIN') {
      items.push({ id: 'admin', label: t('nav_admin') })
    } else {
      if (['DEAN', 'DEPARTMENT_HEAD', 'FINANCE_OFFICER', 'STORE_OFFICER'].includes(role)) {
        items.push({ id: 'organization', label: t('nav_organization') })
      }
      if (['STORE_OFFICER', 'DEAN', 'FINANCE_OFFICER', 'DEPARTMENT_HEAD', 'STREAM', 'SHOP_ASSISTANT'].includes(role)) {
        items.push({ id: 'store', label: t('nav_store') })
      }
      if (role === 'STORE_OFFICER') {
        items.push({ id: 'model19', label: t('nav_model19') })
        items.push({ id: 'model22', label: t('nav_model22') })
      }
      if (['STREAM', 'SHOP_ASSISTANT', 'DEPARTMENT_HEAD', 'DEAN', 'FINANCE_OFFICER', 'STORE_OFFICER'].includes(role)) {
        items.push({ id: 'requisitions', label: t('nav_requisitions') })
      }
      if (['STORE_OFFICER', 'SHOP_ASSISTANT', 'DEPARTMENT_HEAD', 'DEAN', 'FINANCE_OFFICER', 'TECHNICAL_COMMITTEE'].includes(role)) {
        items.push({ id: 'assets', label: t('nav_assets') })
      }
      if (['DEAN', 'FINANCE_OFFICER', 'STORE_OFFICER', 'DEPARTMENT_HEAD'].includes(role)) {
        items.push({ id: 'planning', label: t('nav_planning') })
      }
    }
    items.push({ id: 'settings', label: t('nav_settings') })
    return items
  }, [t, user])

  const effectiveNav = useMemo(() => {
    if (navItems.length === 0) return 'dashboard'
    return navItems.some((n) => n.id === activeNav) ? activeNav : navItems[0].id
  }, [activeNav, navItems])

  const currentNavIndex = useMemo(() => {
    const idx = navItems.findIndex((n) => n.id === effectiveNav)
    return idx >= 0 ? idx : 0
  }, [effectiveNav, navItems])

  useEffect(() => {
    const el = contentScrollRef.current
    if (!el) return undefined
    updateScrollState()
    const raf = window.requestAnimationFrame(updateScrollState)
    let observer = null
    if (typeof ResizeObserver !== 'undefined') {
      observer = new ResizeObserver(updateScrollState)
      observer.observe(el)
      if (el.firstElementChild) observer.observe(el.firstElementChild)
    }
    window.addEventListener('resize', updateScrollState)
    return () => {
      window.cancelAnimationFrame(raf)
      if (observer) observer.disconnect()
      window.removeEventListener('resize', updateScrollState)
    }
  }, [effectiveNav, showStatusBar, statusFilter, headerSearch, updateScrollState])

  function navigateToSection(nextId) {
    setActiveNav(nextId)
    contentScrollRef.current?.scrollTo({ top: 0, behavior: 'smooth' })
  }

  function handleStepScroll(direction) {
    const el = contentScrollRef.current
    if (!el) return
    const step = Math.max(180, Math.round(el.clientHeight * 0.75))
    el.scrollBy({ top: direction * step, behavior: 'smooth' })
  }

  function handleLoginSuccess(auth) {
    saveAuthSession(auth)
    setSession(auth)
    setActiveNav('dashboard')
  }

  async function handleLogout() {
    try {
      await apiRequest('/api/auth/logout', { method: 'POST' })
    } catch {
      // clear local session regardless
    }
    saveAuthSession(null)
    setSession(null)
    setHeaderSearch('')
    setStatusFilter('ALL')
  }

  function handlePasswordChanged() {
    setSession((prev) => {
      if (!prev) return prev
      const updated = {
        ...prev,
        mustChangePassword: false,
        user: prev.user ? { ...prev.user, mustChangePassword: false } : prev.user,
      }
      saveAuthSession(updated)
      return updated
    })
  }

  function handleAvatarChange(nextAvatarUrl) {
    if (!user?.id) return
    try {
      if (nextAvatarUrl) {
        localStorage.setItem(getAvatarStorageKey(user.id), nextAvatarUrl)
      } else {
        localStorage.removeItem(getAvatarStorageKey(user.id))
      }
    } catch {
      // ignore storage quota errors
    }
    setAvatarOverrides((prev) => ({ ...prev, [user.id]: nextAvatarUrl || null }))
  }

  async function handleGlobalRefresh() {
    if (isRefreshing) return
    setIsRefreshing(true)
    const minSpin = new Promise((resolve) => setTimeout(resolve, 380))
    try {
      const [h, ls, me] = await Promise.all([
        apiRequest('/health', { method: 'GET' }, false).catch(() => ({ status: 'Degraded', database: 'Unreachable' })),
        apiRequest('/api/system-locks/status', { method: 'GET' }, false).catch(() => null),
        session?.accessToken ? apiRequest('/api/auth/me').catch(() => null) : Promise.resolve(null),
      ])
      setHealth(h)
      if (ls) setLockStatus(ls)
      if (me) {
        setSession((prev) => {
          if (!prev) return prev
          const updated = { ...prev, user: me, mustChangePassword: me.mustChangePassword }
          saveAuthSession(updated)
          return updated
        })
      }
      setGlobalRefreshTick((tck) => tck + 1)
    } finally {
      await minSpin
      setIsRefreshing(false)
    }
  }

  if (!session || !user) {
    return <LoginView health={health} lockStatus={lockStatus} onLoginSuccess={handleLoginSuccess} />
  }

  const activeLocks = lockStatus?.activeLocks || []
  const blockingUserOrSystemLock = user.role !== 'SYSTEM_ADMIN'
    ? activeLocks.find((l) =>
        l.scopeType === 'FULL_SYSTEM'
        || (l.scopeType === 'USER' && l.targetUserId === user.id)
        || (user.departmentId && l.scopeType === 'DEPARTMENT' && l.targetDepartmentId === user.departmentId))
    : null

  if (blockingUserOrSystemLock) {
    return (
      <div className="auth-page">
        <div className="auth-card">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 12 }}>
            <LanguageSwitcher compact />
            <StatusBadge value="LOCKED" />
          </div>
          <h1 style={{ margin: '0 0 8px', fontSize: 20 }}>{t('systemDeactivatedTitle')}</h1>
          <div className="banner banner-error" style={{ marginBottom: 12 }}>
            <span>{t('systemDeactivatedNotice')}</span>
          </div>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 6, fontSize: 13, marginBottom: 16 }}>
            <div><strong>{t('scopeTargetCol')}:</strong> {blockingUserOrSystemLock.scopeType} {blockingUserOrSystemLock.targetDepartmentCode || ''}</div>
            <div><strong>{t('letterRefCol')}:</strong> {blockingUserOrSystemLock.letterReference}</div>
            <div><strong>{t('reasonCol')}:</strong> {blockingUserOrSystemLock.reason}</div>
            <div><strong>{t('status')}:</strong> {t('indefiniteDuration')}</div>
          </div>
          <div className="btn-row">
            <button
              type="button"
              className="btn btn-secondary refresh-btn"
              style={{ flex: 1, justifyContent: 'center' }}
              disabled={isRefreshing}
              onClick={handleGlobalRefresh}
            >
              <RefreshIcon size={16} spinning={isRefreshing} />
              <span>{t('refresh')}</span>
            </button>
            <button type="button" className="btn btn-danger" style={{ flex: 1 }} onClick={handleLogout}>
              {t('logout')}
            </button>
          </div>
        </div>
      </div>
    )
  }

  if (mustChangePassword) {
    return (
      <ChangePasswordView
        forced
        onPasswordChanged={handlePasswordChanged}
        onLogout={handleLogout}
      />
    )
  }

  const avatarUrl = Object.prototype.hasOwnProperty.call(avatarOverrides, user.id)
    ? avatarOverrides[user.id]
    : loadUserAvatar(user.id)
  const userInitials = getUserInitials(user.fullName, user.username)

  const shellClassName = [
    'app-shell',
    !sidebarOpen ? 'sidebar-collapsed' : '',
    isConfirmOpen ? 'page-blurred' : '',
  ]
    .filter(Boolean)
    .join(' ')

  return (
    <div className={shellClassName}>
      <aside className="sidebar" aria-hidden={!sidebarOpen}>
        <div className="brand">
          <div className="brand-main">
            <span className="brand-badge">
              <BrandLogoIcon size={22} />
            </span>
            <div style={{ minWidth: 0 }}>
              <h1>{t('brandTitle')}</h1>
              <small>{t('brandSubtitle')}</small>
            </div>
          </div>
          <button
            type="button"
            className="sidebar-close-btn"
            aria-label={t('closeSidebarLabel')}
            title={t('closeSidebarLabel')}
            onClick={() => setSidebarOpen(false)}
          >
            <SidebarCloseIcon size={16} />
          </button>
        </div>

        <nav className="nav-list">
          {navItems.map((item) => (
            <button
              key={item.id}
              type="button"
              className={`nav-item ${effectiveNav === item.id ? 'active' : ''}`}
              onClick={() => navigateToSection(item.id)}
            >
              <span className="nav-item-label">
                <NavIcon id={item.id} size={18} />
                <span>{item.label}</span>
              </span>
              {item.id === 'dashboard' && unreadCount > 0 && <span className="badge badge-info">{unreadCount}</span>}
            </button>
          ))}
        </nav>

        <div style={{ borderTop: '1px solid #1e293b', paddingTop: 12, fontSize: 12 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 10, marginBottom: 8 }}>
            <div className="avatar-circle">
              {avatarUrl ? <img src={avatarUrl} alt={user.fullName} /> : userInitials}
            </div>
            <div style={{ minWidth: 0 }}>
              <div style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                <strong>{user.fullName}</strong>
              </div>
              <div style={{ color: '#94a3b8' }}>{tRole(user.role)}</div>
            </div>
          </div>
          <a href="http://localhost:5207/swagger/index.html" target="_blank" rel="noreferrer" style={{ color: '#93c5fd', textDecoration: 'none' }}>
            {t('openSwagger')}
          </a>
        </div>
      </aside>

      <div className="main-area">
        <header className="topbar">
          <div className="topbar-left">
            <button
              type="button"
              className="sidebar-toggle-btn"
              aria-expanded={sidebarOpen}
              aria-label={sidebarOpen ? t('closeSidebarLabel') : t('openSidebarLabel')}
              title={sidebarOpen ? t('closeSidebarLabel') : t('openSidebarLabel')}
              onClick={() => setSidebarOpen((prev) => !prev)}
            >
              <MenuHamburgerIcon size={18} />
            </button>
            <strong className="topbar-title">
              <NavIcon id={effectiveNav} size={18} />
              <span>{navItems.find((n) => n.id === effectiveNav)?.label || t('nav_dashboard')}</span>
            </strong>
            <StatusBadge value={health?.status || 'Checking'} />
          </div>
          <div className="topbar-search">
            <input
              type="search"
              aria-label={t('headerSearchPlaceholder')}
              placeholder={t('headerSearchPlaceholder')}
              value={headerSearch}
              onChange={(e) => setHeaderSearch(e.target.value)}
            />
            {headerSearch && (
              <button
                type="button"
                className="btn btn-secondary btn-sm"
                onClick={() => setHeaderSearch('')}
              >
                {t('clearSearchLabel')}
              </button>
            )}
          </div>
          <div className="topbar-right">
            <button
              type="button"
              className="btn btn-secondary btn-sm refresh-btn"
              disabled={isRefreshing}
              onClick={handleGlobalRefresh}
              title={t('refresh')}
            >
              <RefreshIcon size={15} spinning={isRefreshing} />
              <span>{t('refresh')}</span>
            </button>
            <button
              type="button"
              className={`btn btn-sm ${statusFilter !== 'ALL' || showStatusBar ? 'btn-primary' : 'btn-secondary'}`}
              onClick={() => setShowStatusBar((prev) => !prev)}
            >
              {t('statusFilterBtn')}{statusFilter !== 'ALL' ? `: ${tStatus(statusFilter)}` : ''}
            </button>
            <LanguageSwitcher compact />
            <button
              type="button"
              className="profile-pill"
              title={t('nav_settings')}
              onClick={() => setActiveNav('settings')}
            >
              <span className="avatar-circle">
                {avatarUrl ? <img src={avatarUrl} alt={user.username} /> : userInitials}
              </span>
              <span>
                <strong>{user.username}</strong>
              </span>
              <span className="muted">· {t('nav_settings')}</span>
            </button>
          </div>
        </header>

        {showStatusBar && (
          <div className="status-bar" role="region" aria-label={t('statusFilterBtn')}>
            {['ALL', 'ACTIVE', 'PENDING', 'APPROVED', 'REJECTED', 'LOCKED', 'INACTIVE', 'POSTED', 'LOW_STOCK', 'UNREAD'].map((st) => (
              <button
                key={st}
                type="button"
                className={`status-btn ${statusFilter === st ? 'active' : ''}`}
                onClick={() => setStatusFilter(st)}
              >
                {st === 'ALL' ? t('allStatusesOption') : tStatus(st)}
              </button>
            ))}
            <select
              aria-label={t('statusFilterBtn')}
              className="status-select"
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
            >
              <optgroup label={t('statusGroupQuick')}>
                <option value="ALL">{t('allStatusesOption')}</option>
                <option value="ACTIVE">{tStatus('ACTIVE')}</option>
                <option value="INACTIVE">{tStatus('INACTIVE')}</option>
                <option value="PENDING">{tStatus('PENDING')}</option>
                <option value="APPROVED">{tStatus('APPROVED')}</option>
                <option value="REJECTED">{tStatus('REJECTED')}</option>
                <option value="LOCKED">{tStatus('LOCKED')}</option>
              </optgroup>
              <optgroup label={t('statusGroupWorkflow')}>
                <option value="DRAFT">{tStatus('DRAFT')}</option>
                <option value="SUBMITTED">{tStatus('SUBMITTED')}</option>
                <option value="PENDING_APPROVAL">{tStatus('PENDING_APPROVAL')}</option>
                <option value="RETURNED_FOR_CORRECTION">{tStatus('RETURNED_FOR_CORRECTION')}</option>
                <option value="DEPT_HEAD_REVIEWED">{tStatus('DEPT_HEAD_REVIEWED')}</option>
                <option value="CONSOLIDATED">{tStatus('CONSOLIDATED')}</option>
                <option value="DEAN_APPROVED">{tStatus('DEAN_APPROVED')}</option>
                <option value="FINANCE_VERIFIED">{tStatus('FINANCE_VERIFIED')}</option>
                <option value="ISSUANCE_AUTHORIZED">{tStatus('ISSUANCE_AUTHORIZED')}</option>
                <option value="PARTIALLY_ISSUED">{tStatus('PARTIALLY_ISSUED')}</option>
                <option value="FULFILLED">{tStatus('FULFILLED')}</option>
                <option value="POSTED">{tStatus('POSTED')}</option>
                <option value="AVAILABLE">{tStatus('AVAILABLE')}</option>
                <option value="LOW_STOCK">{tStatus('LOW_STOCK')}</option>
                <option value="UNREAD">{tStatus('UNREAD')}</option>
                <option value="READ">{tStatus('READ')}</option>
              </optgroup>
            </select>
            {statusFilter !== 'ALL' && (
              <button type="button" className="btn btn-secondary btn-sm" onClick={() => setStatusFilter('ALL')}>
                {t('clearSearchLabel')}
              </button>
            )}
          </div>
        )}

        <div className="content-scroll" ref={contentScrollRef} onScroll={updateScrollState}>
          <main className="content">
          {lockStatus?.activeLocks?.length > 0 && (
            <div className="banner banner-error" style={{ marginBottom: 14, flexWrap: 'wrap' }}>
              <span>
                <strong>{t('activeLocksBannerPrefix')}:</strong>{' '}
                {lockStatus.activeLocks
                  .map((l) => `${l.scopeType}${l.targetModule ? ` (${l.targetModule})` : l.targetDepartmentCode ? ` (${l.targetDepartmentCode})` : l.targetUsername ? ` (@${l.targetUsername})` : ''} [${l.letterReference}]`)
                  .join(' · ')}
              </span>
            </div>
          )}
          {(() => {
            const lockedModuleMap = {
              store: 'STORE_OPERATIONS',
              model19: 'STORE_OPERATIONS',
              model22: 'STORE_OPERATIONS',
              requisitions: 'REQUISITIONS',
              assets: 'ASSETS',
              planning: 'PLANNING_AND_REPORTS',
            }
            const targetMod = user.role !== 'SYSTEM_ADMIN' ? lockedModuleMap[effectiveNav] : null
            const activeModLock = targetMod
              ? activeLocks.find((l) => l.scopeType === 'MODULE' && l.targetModule === targetMod)
              : null

            if (activeModLock) {
              return (
                <section className="card">
                  <div className="card-header">
                    <h2 className="card-title">{t('systemDeactivatedTitle')} — {activeModLock.targetModule}</h2>
                    <StatusBadge value="LOCKED" />
                  </div>
                  <div className="banner banner-error">
                    <span>{t('moduleDeactivatedNotice')}</span>
                  </div>
                  <div className="muted" style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
                    <div><strong>{t('letterRefCol')}:</strong> {activeModLock.letterReference}</div>
                    <div><strong>{t('reasonCol')}:</strong> {activeModLock.reason}</div>
                    <div><strong>{t('status')}:</strong> {t('indefiniteDuration')}</div>
                  </div>
                </section>
              )
            }

            return (
              <>
                {effectiveNav === 'dashboard' && <DashboardPage user={user} searchQuery={headerSearch} statusFilter={statusFilter} refreshTick={globalRefreshTick} onUnreadChanged={setUnreadCount} />}
                {effectiveNav === 'organization' && <DepartmentsAndStreamsPage user={user} searchQuery={headerSearch} statusFilter={statusFilter} refreshTick={globalRefreshTick} />}
                {effectiveNav === 'admin' && <AdminPage searchQuery={headerSearch} statusFilter={statusFilter} refreshTick={globalRefreshTick} />}
                {['store', 'model19', 'model22'].includes(effectiveNav) && (
                  <StoreAndShelvesPage
                    user={user}
                    searchQuery={headerSearch}
                    statusFilter={statusFilter}
                    refreshTick={globalRefreshTick}
                    forcedTab={effectiveNav === 'model19' ? 'model19' : effectiveNav === 'model22' ? 'model22' : null}
                    onSelectNavTab={(nextNav) => navigateToSection(nextNav)}
                  />
                )}
                {effectiveNav === 'requisitions' && <RequisitionsAndPurchasesPage user={user} searchQuery={headerSearch} statusFilter={statusFilter} refreshTick={globalRefreshTick} />}
                {effectiveNav === 'assets' && <AssetsWorkshopAndCommitteePage user={user} searchQuery={headerSearch} statusFilter={statusFilter} refreshTick={globalRefreshTick} />}
                {effectiveNav === 'planning' && <PlanningAndReportsPage user={user} searchQuery={headerSearch} statusFilter={statusFilter} refreshTick={globalRefreshTick} />}
                {effectiveNav === 'settings' && (
                  <SettingsPage
                    user={user}
                    theme={theme}
                    onThemeChange={setTheme}
                    avatarUrl={avatarUrl}
                    onAvatarChange={handleAvatarChange}
                    onLogout={handleLogout}
                  />
                )}
              </>
            )
          })()}
          </main>
        </div>

        <footer className="app-footer">
          <div className="footer-meta">
            <span>{t('brandTitle')} · DB: {tStatus(health?.database || '-')}</span>
            <div className="btn-row">
              <button
                type="button"
                className="btn btn-secondary btn-sm"
                onClick={() => handleStepScroll(-1)}
                disabled={!scrollState.canUp}
              >
                ▲ {t('scrollUpBtn')}
              </button>
              <button
                type="button"
                className="btn btn-secondary btn-sm"
                onClick={() => handleStepScroll(1)}
                disabled={!scrollState.canDown}
              >
                ▼ {t('scrollDownBtn')}
              </button>
            </div>
          </div>
          <div className="footer-nav">
            <button
              type="button"
              className="btn btn-secondary btn-sm"
              disabled={currentNavIndex <= 0}
              onClick={() => navigateToSection(navItems[currentNavIndex - 1].id)}
            >
              ← {t('prevBtn')}
            </button>
            <span className="footer-page-indicator">
              {currentNavIndex + 1} / {navItems.length}
            </span>
            <button
              type="button"
              className="btn btn-sm"
              disabled={currentNavIndex >= navItems.length - 1}
              onClick={() => navigateToSection(navItems[currentNavIndex + 1].id)}
            >
              {t('nextBtn')} →
            </button>
          </div>
        </footer>
      </div>
    </div>
  )
}
