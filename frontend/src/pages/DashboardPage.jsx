import { useEffect, useState } from 'react'
import { apiRequest } from '../api/client'
import { FeedbackBanner, SectionCard, StatusBadge } from '../components/UiPrimitives'
import { useI18n } from '../i18n/I18nContext'
import { formatDateTime, matchesSearch, matchesStatus } from '../utils/formatters'

export function DashboardPage({ user, searchQuery = '', statusFilter = 'ALL', refreshTick = 0, onUnreadChanged }) {
  const { lang, t, tRole } = useI18n()
  const [summary, setSummary] = useState(null)
  const [notifications, setNotifications] = useState([])
  const [feedback, setFeedback] = useState(null)
  const [loading, setLoading] = useState(false)
  const [reloadTick, setReloadTick] = useState(0)

  useEffect(() => {
    let active = true
    Promise.all([
      apiRequest('/api/reports/dashboard'),
      apiRequest('/api/notifications?size=15'),
    ])
      .then(([dash, notifPage]) => {
        if (!active) return
        setSummary(dash)
        setNotifications(notifPage?.content || [])
        onUnreadChanged?.(dash?.unreadNotificationsCount ?? 0)
      })
      .catch((err) => {
        if (active) setFeedback({ type: 'error', message: err.message })
      })
      .finally(() => {
        if (active) setLoading(false)
      })
    return () => {
      active = false
    }
  }, [onUnreadChanged, reloadTick, refreshTick])

  function refresh() {
    setLoading(true)
    setReloadTick((tck) => tck + 1)
  }

  async function markRead(id) {
    try {
      await apiRequest(`/api/notifications/${id}/read`, { method: 'PATCH' })
      refresh()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function markAllRead() {
    try {
      await apiRequest('/api/notifications/read-all', { method: 'POST' })
      refresh()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  const visibleNotifications = notifications.filter((n) =>
    matchesSearch(searchQuery, n.notificationType, n.title, n.message, n.isRead ? 'READ' : 'UNREAD')
    && matchesStatus(statusFilter, n.isRead ? 'READ' : 'UNREAD', n.notificationType),
  )

  return (
    <div>
      <FeedbackBanner feedback={feedback} onDismiss={() => setFeedback(null)} />

      <SectionCard
        title={`${t('welcomePrefix')} ${user.fullName} (${tRole(user.role)})`}
        actions={
          <button type="button" className="btn btn-secondary btn-sm" onClick={refresh} disabled={loading}>
            {t('refresh')}
          </button>
        }
      >
        <div className="muted">
          {t('username')}: <strong>{user.username}</strong>
          {user.departmentCode ? ` · ${t('departmentLabel')}: ${user.departmentCode} (${user.departmentName})` : ''}
          {user.streamCode ? ` · ${t('streamLabel')}: ${user.streamCode}` : ''}
        </div>
      </SectionCard>

      {summary && (
        <div className="kpi-grid">
          <div className="kpi-card"><div className="kpi-label">{t('kpiActiveShelves')}</div><div className="kpi-value">{summary.activeShelvesCount}</div></div>
          <div className="kpi-card"><div className="kpi-label">{t('kpiPendingShelves')}</div><div className="kpi-value">{summary.pendingShelvesCount}</div></div>
          <div className="kpi-card"><div className="kpi-label">{t('kpiActiveItems')}</div><div className="kpi-value">{summary.totalActiveItems}</div></div>
          <div className="kpi-card"><div className="kpi-label">{t('kpiLowStock')}</div><div className="kpi-value">{summary.lowStockItemsCount}</div></div>
          <div className="kpi-card"><div className="kpi-label">{t('kpiPendingReqs')}</div><div className="kpi-value">{summary.pendingRequisitionsCount}</div></div>
          <div className="kpi-card"><div className="kpi-label">{t('kpiAuthorizedReqs')}</div><div className="kpi-value">{summary.authorizedRequisitionsCount}</div></div>
          <div className="kpi-card"><div className="kpi-label">{t('kpiTotalAssets')}</div><div className="kpi-value">{summary.totalAssetsCount}</div></div>
          <div className="kpi-card"><div className="kpi-label">{t('kpiInMaintenance')}</div><div className="kpi-value">{summary.assetsInMaintenanceCount}</div></div>
          <div className="kpi-card"><div className="kpi-label">{t('kpiOpenReports')}</div><div className="kpi-value">{summary.openConditionReportsCount}</div></div>
          <div className="kpi-card"><div className="kpi-label">{t('kpiUnreadNotifs')}</div><div className="kpi-value">{summary.unreadNotificationsCount}</div></div>
        </div>
      )}

      <SectionCard
        title={t('notifications')}
        actions={
          <button type="button" className="btn btn-secondary btn-sm" onClick={markAllRead}>
            {t('markAllRead')}
          </button>
        }
      >
        {notifications.length === 0 ? (
          <div className="muted">{t('noNotifications')}</div>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{t('colType')}</th>
                  <th>{t('colTitle')}</th>
                  <th>{t('colMessage')}</th>
                  <th>{t('status')}</th>
                  <th>{t('created')}</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {visibleNotifications.map((n) => (
                  <tr key={n.id}>
                    <td><StatusBadge value={n.notificationType} /></td>
                    <td><strong>{n.title}</strong></td>
                    <td>{n.message}</td>
                    <td><StatusBadge value={n.isRead ? 'READ' : 'UNREAD'} /></td>
                    <td>{formatDateTime(n.createdAt, lang)}</td>
                    <td>
                      {!n.isRead && (
                        <button type="button" className="btn btn-secondary btn-sm" onClick={() => markRead(n.id)}>
                          {t('markRead')}
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </SectionCard>
    </div>
  )
}
