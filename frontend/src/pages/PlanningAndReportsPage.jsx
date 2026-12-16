import { useEffect, useState } from 'react'
import { apiRequest, downloadPdf } from '../api/client'
import { FeedbackBanner, SectionCard, StatusBadge } from '../components/UiPrimitives'
import { useI18n } from '../i18n/I18nContext'
import { matchesSearch, matchesStatus } from '../utils/formatters'

export function PlanningAndReportsPage({ user, searchQuery = '', statusFilter = 'ALL', refreshTick = 0 }) {
  const { t } = useI18n()
  const [feedback, setFeedback] = useState(null)
  const [reloadTick, setReloadTick] = useState(0)
  const [standards, setStandards] = useState([])
  const [plans, setPlans] = useState([])
  const [departments, setDepartments] = useState([])
  const [items, setItems] = useState([])
  const [storeReport, setStoreReport] = useState(null)
  const [financialReport, setFinancialReport] = useState(null)

  const [stdForm, setStdForm] = useState(() => ({ itemId: '', quantityPerStaff: 1, effectiveFrom: new Date().toISOString().slice(0, 10) }))
  const [calcForm, setCalcForm] = useState({ planYear: 2026, planMonth: 12, departmentId: '' })
  const [staffUpdate, setStaffUpdate] = useState({ departmentId: '', staffCount: 0 })

  const isDean = user.role === 'DEAN'
  const isFinance = user.role === 'FINANCE_OFFICER'
  const isStore = user.role === 'STORE_OFFICER'

  useEffect(() => {
    let active = true
    Promise.all([
      apiRequest('/api/planning/standards'),
      ['DEAN', 'FINANCE_OFFICER', 'STORE_OFFICER', 'DEPARTMENT_HEAD'].includes(user.role)
        ? apiRequest('/api/planning?size=20')
        : Promise.resolve(null),
      apiRequest('/api/departments?size=50'),
      apiRequest('/api/items?size=50'),
      ['STORE_OFFICER', 'FINANCE_OFFICER', 'DEAN'].includes(user.role)
        ? apiRequest('/api/reports/store-inventory')
        : Promise.resolve(null),
      ['FINANCE_OFFICER', 'DEAN'].includes(user.role)
        ? apiRequest('/api/reports/financial')
        : Promise.resolve(null),
    ])
      .then(([st, pl, dp, it, sr, fr]) => {
        if (!active) return
        setStandards(st || [])
        setPlans(pl?.content || [])
        setDepartments(dp?.content || [])
        setItems(it?.content || [])
        setStoreReport(sr)
        setFinancialReport(fr)
      })
      .catch((err) => {
        if (active) setFeedback({ type: 'error', message: err.message })
      })
    return () => {
      active = false
    }
  }, [reloadTick, refreshTick, user.role])

  function reload() {
    setReloadTick((tck) => tck + 1)
  }

  async function saveStaffCount(e) {
    e.preventDefault()
    try {
      const updated = await apiRequest(`/api/departments/${Number(staffUpdate.departmentId)}/staff-count`, {
        method: 'PATCH',
        body: { staffCount: Number(staffUpdate.staffCount) },
      })
      setFeedback({ type: 'success', message: `${updated.code}: ${updated.staffCount}` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function saveStandard(e) {
    e.preventDefault()
    try {
      await apiRequest('/api/planning/standards', {
        method: 'POST',
        body: {
          itemId: Number(stdForm.itemId),
          quantityPerStaff: Number(stdForm.quantityPerStaff),
          effectiveFrom: stdForm.effectiveFrom,
          active: true,
        },
      })
      setFeedback({ type: 'success', message: 'OK' })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function calculatePlan(e) {
    e.preventDefault()
    try {
      const plan = await apiRequest('/api/planning/calculate', {
        method: 'POST',
        body: {
          planYear: Number(calcForm.planYear),
          planMonth: Number(calcForm.planMonth),
          departmentId: Number(calcForm.departmentId),
        },
      })
      setFeedback({ type: 'success', message: `${plan.planCode} — OK` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function planAction(id, action, body = null) {
    try {
      await apiRequest(`/api/planning/${id}/${action}`, { method: 'POST', body })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function handlePdfDownload(endpoint, filename) {
    try {
      await downloadPdf(endpoint, filename)
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  return (
    <div>
      <FeedbackBanner feedback={feedback} onDismiss={() => setFeedback(null)} />

      <SectionCard title={t('downloadPdfReports')}>
        <div className="btn-row">
          {(isStore || isFinance || isDean) && (
            <button type="button" className="btn" onClick={() => handlePdfDownload('/api/reports/pdf/store-inventory', 'store-inventory-report.pdf')}>
              {t('storeInventoryPdf')}
            </button>
          )}
          {(isFinance || isDean) && (
            <button type="button" className="btn" onClick={() => handlePdfDownload('/api/reports/pdf/financial', 'financial-report.pdf')}>
              {t('financialReportPdf')}
            </button>
          )}
          {(isDean || isStore) && (
            <button type="button" className="btn" onClick={() => handlePdfDownload('/api/reports/pdf/disposals', 'disposals-report.pdf')}>
              {t('disposalsReportPdf')}
            </button>
          )}
          <button type="button" className="btn btn-secondary" onClick={() => handlePdfDownload('/api/reports/pdf/monthly-consumption', 'monthly-consumption-report.pdf')}>
            {t('monthlyConsumptionPdf')}
          </button>
        </div>
      </SectionCard>

      {isDean && (
        <>
          <SectionCard title={t('manageDeptStaffCount')}>
            <form onSubmit={saveStaffCount} className="form-grid">
              <div className="field">
                <label>{t('departmentLabel')}</label>
                <select value={staffUpdate.departmentId} onChange={(e) => setStaffUpdate({ ...staffUpdate, departmentId: e.target.value })} required>
                  <option value="">{t('selectDepartment')}</option>
                  {departments.map((d) => <option key={d.id} value={d.id}>{d.code} - {d.name} ({d.staffCount})</option>)}
                </select>
              </div>
              <div className="field"><label>{t('newStaffCount')}</label><input type="number" min="0" value={staffUpdate.staffCount} onChange={(e) => setStaffUpdate({ ...staffUpdate, staffCount: e.target.value })} required /></div>
              <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('updateStaffCountBtn')}</button></div>
            </form>
          </SectionCard>

          <SectionCard title={t('configureMonthlyStandard')}>
            <form onSubmit={saveStandard} className="form-grid">
              <div className="field">
                <label>{t('consumableItem')}</label>
                <select value={stdForm.itemId} onChange={(e) => setStdForm({ ...stdForm, itemId: e.target.value })} required>
                  <option value="">{t('selectItem')}</option>
                  {items.filter((i) => i.itemType === 'CONSUMABLE').map((i) => <option key={i.id} value={i.id}>{i.itemCode} - {i.name}</option>)}
                </select>
              </div>
              <div className="field"><label>{t('quantityPerStaff')}</label><input type="number" step="0.01" min="0.01" value={stdForm.quantityPerStaff} onChange={(e) => setStdForm({ ...stdForm, quantityPerStaff: e.target.value })} required /></div>
              <div className="field"><label>{t('effectiveFrom')}</label><input type="date" value={stdForm.effectiveFrom} onChange={(e) => setStdForm({ ...stdForm, effectiveFrom: e.target.value })} required /></div>
              <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('saveStandardBtn')}</button></div>
            </form>
          </SectionCard>
        </>
      )}

      {(isDean || isFinance || isStore) && (
        <SectionCard title={t('calculateMonthlyPlan')}>
          <form onSubmit={calculatePlan} className="form-grid">
            <div className="field"><label>{t('year')}</label><input type="number" min="2000" max="2100" value={calcForm.planYear} onChange={(e) => setCalcForm({ ...calcForm, planYear: e.target.value })} required /></div>
            <div className="field"><label>{t('month')}</label><input type="number" min="1" max="12" value={calcForm.planMonth} onChange={(e) => setCalcForm({ ...calcForm, planMonth: e.target.value })} required /></div>
            <div className="field">
              <label>{t('departmentLabel')}</label>
              <select value={calcForm.departmentId} onChange={(e) => setCalcForm({ ...calcForm, departmentId: e.target.value })} required>
                <option value="">{t('selectDepartment')}</option>
                {departments.map((d) => <option key={d.id} value={d.id}>{d.code} - {d.name} ({d.staffCount})</option>)}
              </select>
            </div>
            <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('calculatePlanBtn')}</button></div>
          </form>
        </SectionCard>
      )}

      <SectionCard title={t('monthlyPlansAndStandards')}>
        <div className="muted" style={{ marginBottom: 10 }}>{t('activeStandardsLabel')}: {standards.length}</div>
        <div className="table-wrap">
          <table>
            <thead><tr><th>{t('planCode')}</th><th>{t('periodCol')}</th><th>{t('deptStaffCol')}</th><th>{t('status')}</th><th>{t('actions')}</th></tr></thead>
            <tbody>
              {plans
                .filter((p) =>
                  matchesSearch(searchQuery, p.planCode, p.planYear, p.planMonth, p.departmentCode, p.status)
                  && matchesStatus(statusFilter, p.status),
                )
                .map((p) => (
                <tr key={p.id}>
                  <td><strong>{p.planCode}</strong></td>
                  <td>{p.planYear}-{String(p.planMonth).padStart(2, '0')}</td>
                  <td>{p.departmentCode} ({p.staffCountSnapshot})</td>
                  <td><StatusBadge value={p.status} /></td>
                  <td className="btn-row">
                    {isFinance && p.status === 'CALCULATED' && (
                      <button type="button" className="btn btn-sm" onClick={() => planAction(p.id, 'authorize', {})}>{t('authorizeBtn')}</button>
                    )}
                    {(isFinance || isStore) && p.status === 'FINANCE_AUTHORIZED' && (
                      <button type="button" className="btn btn-sm" onClick={() => planAction(p.id, 'generate-distribution-order')}>{t('distributionOrderBtn')}</button>
                    )}
                    {isStore && p.status === 'DISTRIBUTION_ORDERED' && (
                      <button type="button" className="btn btn-success btn-sm" onClick={() => planAction(p.id, 'fulfill')}>{t('fulfillBtn')}</button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </SectionCard>

      {(storeReport || financialReport) && (
        <SectionCard title={t('summaryMetrics')}>
          <div className="kpi-grid" style={{ marginBottom: 0 }}>
            {storeReport && (
              <>
                <div className="kpi-card"><div className="kpi-label">{t('distinctStoreItems')}</div><div className="kpi-value">{storeReport.totalDistinctItems}</div></div>
                <div className="kpi-card"><div className="kpi-label">{t('inventoryValuation')}</div><div className="kpi-value">{storeReport.totalInventoryValuation}</div></div>
              </>
            )}
            {financialReport && (
              <>
                <div className="kpi-card"><div className="kpi-label">{t('receivingTotal')}</div><div className="kpi-value">{financialReport.totalReceivedValue}</div></div>
                <div className="kpi-card"><div className="kpi-label">Depreciation ({financialReport.fiscalYear})</div><div className="kpi-value">{financialReport.totalDepreciationForFiscalYear}</div></div>
              </>
            )}
          </div>
        </SectionCard>
      )}
    </div>
  )
}
