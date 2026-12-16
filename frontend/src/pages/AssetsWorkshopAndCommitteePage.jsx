import { useEffect, useState } from 'react'
import { apiRequest } from '../api/client'
import { FeedbackBanner, SectionCard, StatusBadge } from '../components/UiPrimitives'
import { useI18n } from '../i18n/I18nContext'
import { matchesSearch, matchesStatus } from '../utils/formatters'

export function AssetsWorkshopAndCommitteePage({ user, searchQuery = '', statusFilter = 'ALL', refreshTick = 0 }) {
  const { t, tRole, tStatus } = useI18n()
  const [tab, setTab] = useState(
    user.role === 'SHOP_ASSISTANT' ? 'workshop' : user.role === 'TECHNICAL_COMMITTEE' ? 'committee' : 'assets',
  )
  const [feedback, setFeedback] = useState(null)
  const [reloadTick, setReloadTick] = useState(0)

  const [assets, setAssets] = useState([])
  const [items, setItems] = useState([])
  const [departments, setDepartments] = useState([])
  const [shelves, setShelves] = useState([])
  const [maintenanceList, setMaintenanceList] = useState([])
  const [compensations, setCompensations] = useState([])
  const [workshopTx, setWorkshopTx] = useState([])
  const [clearances, setClearances] = useState([])
  const [inspections, setInspections] = useState([])
  const [disposals, setDisposals] = useState([])
  const [stockTakings, setStockTakings] = useState([])

  const [assetForm, setAssetForm] = useState({ assetTag: '', serialNumber: '', itemId: '', acquisitionCost: 15000, usefulLifeYears: 5, condition: 'NEW' })
  const [assignForm, setAssignForm] = useState({ assetId: '', assignedToUserId: '', departmentId: '', notes: '' })
  const [transferForm, setTransferForm] = useState({ assetId: '', toUserId: '', toDepartmentId: '', reason: '' })
  const [maintForm, setMaintForm] = useState({ assetId: '', maintenanceType: 'CORRECTIVE', description: '', vendorOrTechnician: '', cost: 0, startImmediately: true })
  const [depForm, setDepForm] = useState({ assetId: '', fiscalYear: 2026, periodStart: '2026-01-01', periodEnd: '2026-12-31', method: 'STRAIGHT_LINE' })
  const [depResult, setDepResult] = useState(null)
  const [compForm, setCompForm] = useState({ assetId: '', responsibleUserId: '', reason: 'DAMAGE', assessedAmount: 500, notes: '' })
  const [stForm, setStForm] = useState({ fiscalYear: 2026, remarks: '' })
  const [stCountForm, setStCountForm] = useState({ sessionId: '', itemId: '', shelfId: '', countedQuantity: 0, remarks: '' })
  const [wsForm, setWsForm] = useState({ borrowerType: 'STUDENT', borrowerName: '', borrowerIdNumber: '', itemId: '', assetId: '', quantityRequested: 1, issueImmediately: true })
  const [clrEmployeeId, setClrEmployeeId] = useState('')
  const [userCard, setUserCard] = useState(null)
  const [disposalForm, setDisposalForm] = useState({ assetId: '', recommendedAction: 'DISPOSAL', technicalReportSummary: '' })

  const isStore = user.role === 'STORE_OFFICER'
  const isDean = user.role === 'DEAN'
  const isFinance = user.role === 'FINANCE_OFFICER'
  const isCommittee = user.role === 'TECHNICAL_COMMITTEE'
  const isShop = user.role === 'SHOP_ASSISTANT'

  useEffect(() => {
    let active = true
    Promise.all([
      apiRequest('/api/items?size=50'),
      apiRequest('/api/departments?size=50'),
      isStore || isDean ? apiRequest('/api/shelves?size=50') : Promise.resolve(null),
      ['STORE_OFFICER', 'DEAN', 'DEPARTMENT_HEAD', 'FINANCE_OFFICER', 'TECHNICAL_COMMITTEE', 'SHOP_ASSISTANT'].includes(user.role)
        ? apiRequest('/api/assets?size=30')
        : Promise.resolve(null),
      isStore || isDean || isFinance ? apiRequest('/api/maintenance?size=20') : Promise.resolve(null),
      isStore || isDean || isFinance ? apiRequest('/api/assets/compensations?size=20') : Promise.resolve(null),
      ['SHOP_ASSISTANT', 'DEPARTMENT_HEAD', 'DEAN', 'STORE_OFFICER'].includes(user.role)
        ? apiRequest('/api/workshop?size=30')
        : Promise.resolve(null),
      ['STORE_OFFICER', 'DEAN', 'DEPARTMENT_HEAD', 'FINANCE_OFFICER'].includes(user.role)
        ? apiRequest('/api/clearances?size=20')
        : Promise.resolve(null),
      ['TECHNICAL_COMMITTEE', 'DEAN', 'STORE_OFFICER', 'FINANCE_OFFICER', 'DEPARTMENT_HEAD'].includes(user.role)
        ? apiRequest('/api/technical-inspections?size=20')
        : Promise.resolve(null),
      ['TECHNICAL_COMMITTEE', 'DEAN', 'STORE_OFFICER', 'DEPARTMENT_HEAD', 'FINANCE_OFFICER'].includes(user.role)
        ? apiRequest('/api/disposals?size=20')
        : Promise.resolve(null),
      isStore || isDean ? apiRequest('/api/stock-taking?size=15') : Promise.resolve(null),
    ])
      .then(([it, dp, sh, as, mt, cp, ws, cl, ti, dis, st]) => {
        if (!active) return
        setItems(it?.content || [])
        setDepartments(dp?.content || [])
        setShelves(sh?.content || [])
        setAssets(as?.content || [])
        setMaintenanceList(mt?.content || [])
        setCompensations(cp?.content || [])
        setWorkshopTx(ws?.content || [])
        setClearances(cl?.content || [])
        setInspections(ti?.content || [])
        setDisposals(dis?.content || [])
        setStockTakings(st?.content || [])
      })
      .catch((err) => {
        if (active) setFeedback({ type: 'error', message: err.message })
      })
    return () => {
      active = false
    }
  }, [isDean, isFinance, isStore, reloadTick, refreshTick, user.role])

  function reload() {
    setReloadTick((tck) => tck + 1)
  }

  async function registerAsset(e) {
    e.preventDefault()
    try {
      const created = await apiRequest('/api/assets', {
        method: 'POST',
        body: {
          assetTag: assetForm.assetTag || null,
          serialNumber: assetForm.serialNumber || null,
          itemId: Number(assetForm.itemId),
          acquisitionCost: Number(assetForm.acquisitionCost),
          usefulLifeYears: Number(assetForm.usefulLifeYears),
          condition: assetForm.condition,
        },
      })
      setFeedback({ type: 'success', message: `${created.assetTag} — OK` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function assignAsset(e) {
    e.preventDefault()
    try {
      const res = await apiRequest(`/api/assets/${Number(assignForm.assetId)}/assign`, {
        method: 'POST',
        body: {
          assignedToUserId: Number(assignForm.assignedToUserId),
          departmentId: Number(assignForm.departmentId),
          notes: assignForm.notes || null,
        },
      })
      setFeedback({ type: 'success', message: `${res.assetTag} → ${res.currentHolderUsername}` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function transferAsset(e) {
    e.preventDefault()
    try {
      const res = await apiRequest(`/api/assets/${Number(transferForm.assetId)}/transfer`, {
        method: 'POST',
        body: {
          toUserId: Number(transferForm.toUserId),
          toDepartmentId: Number(transferForm.toDepartmentId),
          reason: transferForm.reason,
        },
      })
      setFeedback({ type: 'success', message: `${res.assetTag} → ${res.toUsername}` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function scheduleMaintenance(e) {
    e.preventDefault()
    try {
      const res = await apiRequest('/api/maintenance', {
        method: 'POST',
        body: {
          assetId: Number(maintForm.assetId),
          maintenanceType: maintForm.maintenanceType,
          description: maintForm.description,
          vendorOrTechnician: maintForm.vendorOrTechnician || null,
          cost: Number(maintForm.cost),
          startImmediately: maintForm.startImmediately,
        },
      })
      setFeedback({ type: 'success', message: `#${res.id} — OK` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function completeMaintenance(id) {
    try {
      await apiRequest(`/api/maintenance/${id}/complete`, { method: 'POST', body: { postMaintenanceCondition: 'GOOD' } })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function calculateDepreciation(e) {
    e.preventDefault()
    try {
      const res = await apiRequest('/api/assets/depreciation', {
        method: 'POST',
        body: {
          assetId: Number(depForm.assetId),
          fiscalYear: Number(depForm.fiscalYear),
          periodStart: depForm.periodStart,
          periodEnd: depForm.periodEnd,
          method: depForm.method,
        },
      })
      setDepResult(res)
      setFeedback({ type: 'success', message: `${res.assetTag}: ${res.closingBookValue}` })
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function assessCompensation(e) {
    e.preventDefault()
    try {
      const res = await apiRequest('/api/assets/compensations', {
        method: 'POST',
        body: {
          assetId: Number(compForm.assetId),
          responsibleUserId: Number(compForm.responsibleUserId),
          reason: compForm.reason,
          assessedAmount: Number(compForm.assessedAmount),
          notes: compForm.notes || null,
        },
      })
      setFeedback({ type: 'success', message: `#${res.id} — ${res.assessedAmount}` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function payOrWaiveComp(comp, waive) {
    try {
      if (waive) {
        await apiRequest(`/api/assets/compensations/${comp.id}/waive`, { method: 'POST', body: { amount: 0.01, notes: 'Waived' } })
      } else {
        await apiRequest(`/api/assets/compensations/${comp.id}/payment`, {
          method: 'POST',
          body: { amount: comp.assessedAmount - comp.paidAmount, notes: 'Settled' },
        })
      }
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function createStockTaking(e) {
    e.preventDefault()
    try {
      const res = await apiRequest('/api/stock-taking', {
        method: 'POST',
        body: { fiscalYear: Number(stForm.fiscalYear), remarks: stForm.remarks || null },
      })
      setFeedback({ type: 'success', message: `${res.sessionCode} (#${res.id})` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function recordStockCounts(e) {
    e.preventDefault()
    try {
      await apiRequest(`/api/stock-taking/${Number(stCountForm.sessionId)}/counts`, {
        method: 'POST',
        body: {
          items: [{
            itemId: Number(stCountForm.itemId),
            shelfId: Number(stCountForm.shelfId),
            countedQuantity: Number(stCountForm.countedQuantity),
            remarks: stCountForm.remarks || null,
          }],
        },
      })
      setFeedback({ type: 'success', message: `#${stCountForm.sessionId} — OK` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function stockTakingAction(id, action, body = null) {
    try {
      await apiRequest(`/api/stock-taking/${id}/${action}`, { method: 'POST', body })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function createWorkshopTx(e) {
    e.preventDefault()
    try {
      const created = await apiRequest('/api/workshop/requests', {
        method: 'POST',
        body: {
          ...wsForm,
          itemId: Number(wsForm.itemId),
          assetId: wsForm.assetId ? Number(wsForm.assetId) : null,
          quantityRequested: Number(wsForm.quantityRequested),
        },
      })
      setFeedback({ type: 'success', message: `${created.transactionNumber} — ${tStatus(created.status)}` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function returnWorkshop(id, qty) {
    try {
      await apiRequest(`/api/workshop/${id}/return`, {
        method: 'POST',
        body: { quantityReturned: qty, damageOrLossReported: false },
      })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function lookupClearanceCard(e) {
    e.preventDefault()
    try {
      const card = await apiRequest(`/api/clearances/employees/${Number(clrEmployeeId)}/user-card`)
      setUserCard(card)
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function verifyClearance() {
    try {
      const res = await apiRequest(`/api/clearances/employees/${Number(clrEmployeeId)}`, {
        method: 'POST',
        body: { remarks: 'Verified' },
      })
      setFeedback({ type: 'success', message: `${res.clearanceNumber}: ${tStatus(res.status)}` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function createDisposal(e) {
    e.preventDefault()
    try {
      const res = await apiRequest('/api/disposals', {
        method: 'POST',
        body: {
          assetId: Number(disposalForm.assetId),
          recommendedAction: disposalForm.recommendedAction,
          technicalReportSummary: disposalForm.technicalReportSummary || null,
        },
      })
      setFeedback({ type: 'success', message: `${res.disposalNumber} — OK` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function disposalStep(id, action, body = null) {
    try {
      await apiRequest(`/api/disposals/${id}/${action}`, { method: 'POST', body })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  return (
    <div>
      <FeedbackBanner feedback={feedback} onDismiss={() => setFeedback(null)} />

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'assets' ? 'active' : ''}`} onClick={() => setTab('assets')}>{t('tabAssets')}</button>
        {(isStore || isDean || isFinance) && <button type="button" className={`tab-btn ${tab === 'lifecycle' ? 'active' : ''}`} onClick={() => setTab('lifecycle')}>{t('tabLifecycle')}</button>}
        <button type="button" className={`tab-btn ${tab === 'workshop' ? 'active' : ''}`} onClick={() => setTab('workshop')}>{t('tabWorkshop')}</button>
        <button type="button" className={`tab-btn ${tab === 'clearances' ? 'active' : ''}`} onClick={() => setTab('clearances')}>{t('tabClearances')}</button>
        <button type="button" className={`tab-btn ${tab === 'committee' ? 'active' : ''}`} onClick={() => setTab('committee')}>{t('tabCommittee')}</button>
      </div>

      {tab === 'assets' && (
        <>
          {isStore && (
            <>
              <SectionCard title={t('registerFixedAsset')}>
                <form onSubmit={registerAsset} className="form-grid">
                  <div className="field"><label>{t('collegeAssetIdOptional')}</label><input value={assetForm.assetTag} onChange={(e) => setAssetForm({ ...assetForm, assetTag: e.target.value })} placeholder={t('autoGenPlaceholder')} /></div>
                  <div className="field"><label>{t('factorySerial')}</label><input value={assetForm.serialNumber} onChange={(e) => setAssetForm({ ...assetForm, serialNumber: e.target.value })} /></div>
                  <div className="field">
                    <label>{t('catalogItem')}</label>
                    <select value={assetForm.itemId} onChange={(e) => setAssetForm({ ...assetForm, itemId: e.target.value })} required>
                      <option value="">{t('selectItem')}</option>
                      {items.map((i) => <option key={i.id} value={i.id}>{i.itemCode} - {i.name}</option>)}
                    </select>
                  </div>
                  <div className="field"><label>{t('acquisitionCost')}</label><input type="number" step="0.01" min="0" value={assetForm.acquisitionCost} onChange={(e) => setAssetForm({ ...assetForm, acquisitionCost: e.target.value })} required /></div>
                  <div className="field"><label>{t('usefulLifeYears')}</label><input type="number" min="1" value={assetForm.usefulLifeYears} onChange={(e) => setAssetForm({ ...assetForm, usefulLifeYears: e.target.value })} /></div>
                  <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('registerAssetBtn')}</button></div>
                </form>
              </SectionCard>

              <SectionCard title={t('assignOrTransfer')}>
                <div className="form-grid">
                  <form onSubmit={assignAsset} style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                    <strong>{t('assignAsset')}</strong>
                    <div className="field"><label>{t('assetId')}</label><input type="number" min="1" value={assignForm.assetId} onChange={(e) => setAssignForm({ ...assignForm, assetId: e.target.value })} required /></div>
                    <div className="field"><label>{t('userId')}</label><input type="number" min="1" value={assignForm.assignedToUserId} onChange={(e) => setAssignForm({ ...assignForm, assignedToUserId: e.target.value })} required /></div>
                    <div className="field">
                      <label>{t('departmentLabel')}</label>
                      <select value={assignForm.departmentId} onChange={(e) => setAssignForm({ ...assignForm, departmentId: e.target.value })} required>
                        <option value="">{t('selectDepartment')}</option>
                        {departments.map((d) => <option key={d.id} value={d.id}>{d.code} - {d.name}</option>)}
                      </select>
                    </div>
                    <button type="submit" className="btn btn-sm">{t('assignAsset')}</button>
                  </form>

                  <form onSubmit={transferAsset} style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                    <strong>{t('transferAsset')}</strong>
                    <div className="field"><label>{t('assetId')}</label><input type="number" min="1" value={transferForm.assetId} onChange={(e) => setTransferForm({ ...transferForm, assetId: e.target.value })} required /></div>
                    <div className="field"><label>{t('newHolderUserId')}</label><input type="number" min="1" value={transferForm.toUserId} onChange={(e) => setTransferForm({ ...transferForm, toUserId: e.target.value })} required /></div>
                    <div className="field">
                      <label>{t('targetDepartment')}</label>
                      <select value={transferForm.toDepartmentId} onChange={(e) => setTransferForm({ ...transferForm, toDepartmentId: e.target.value })} required>
                        <option value="">{t('selectDepartment')}</option>
                        {departments.map((d) => <option key={d.id} value={d.id}>{d.code} - {d.name}</option>)}
                      </select>
                    </div>
                    <div className="field"><label>{t('reason')}</label><input value={transferForm.reason} onChange={(e) => setTransferForm({ ...transferForm, reason: e.target.value })} required /></div>
                    <button type="submit" className="btn btn-sm">{t('transferAsset')}</button>
                  </form>
                </div>
              </SectionCard>
            </>
          )}

          <SectionCard title={t('registeredAssets')}>
            <div className="table-wrap">
              <table>
                <thead><tr><th>{t('id')}</th><th>{t('assetTag')}</th><th>{t('serialNo')}</th><th>{t('itemLabel')}</th><th>{t('holderDeptCol')}</th><th>{t('conditionLabel')}</th><th>{t('status')}</th></tr></thead>
                <tbody>
                  {assets
                    .filter((a) => matchesSearch(searchQuery, a.assetTag, a.serialNumber, a.itemCode, a.itemName, a.currentHolderUsername, a.currentDepartmentCode, a.shelfCode, a.condition, a.status) && matchesStatus(statusFilter, a.status, a.condition))
                    .map((a) => (
                    <tr key={a.id}>
                      <td>{a.id}</td>
                      <td><strong>{a.assetTag}</strong></td><td>{a.serialNumber || '-'}</td>
                      <td>{a.itemCode} - {a.itemName}</td>
                      <td>{a.currentHolderUsername || tStatus('IN_STORE')} ({a.currentDepartmentCode || a.shelfCode || '-'})</td>
                      <td><StatusBadge value={a.condition} /></td>
                      <td><StatusBadge value={a.status} /></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </SectionCard>
        </>
      )}

      {tab === 'lifecycle' && (isStore || isDean || isFinance) && (
        <>
          {isStore && (
            <SectionCard title={t('assetMaintenance')}>
              <form onSubmit={scheduleMaintenance} className="form-grid">
                <div className="field"><label>{t('assetId')}</label><input type="number" min="1" value={maintForm.assetId} onChange={(e) => setMaintForm({ ...maintForm, assetId: e.target.value })} required /></div>
                <div className="field">
                  <label>{t('colType')}</label>
                  <select value={maintForm.maintenanceType} onChange={(e) => setMaintForm({ ...maintForm, maintenanceType: e.target.value })}>
                    <option value="CORRECTIVE">CORRECTIVE</option>
                    <option value="PREVENTIVE">PREVENTIVE</option>
                  </select>
                </div>
                <div className="field"><label>{t('vendorTech')}</label><input value={maintForm.vendorOrTechnician} onChange={(e) => setMaintForm({ ...maintForm, vendorOrTechnician: e.target.value })} /></div>
                <div className="field"><label>{t('cost')}</label><input type="number" min="0" step="0.01" value={maintForm.cost} onChange={(e) => setMaintForm({ ...maintForm, cost: e.target.value })} /></div>
                <div className="field"><label>{t('description')}</label><input value={maintForm.description} onChange={(e) => setMaintForm({ ...maintForm, description: e.target.value })} required /></div>
                <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('recordMaintenanceBtn')}</button></div>
              </form>
              <div className="table-wrap" style={{ marginTop: 12 }}>
                <table>
                  <thead><tr><th>{t('id')}</th><th>{t('assetTag')}</th><th>{t('colType')}</th><th>{t('cost')}</th><th>{t('status')}</th><th /></tr></thead>
                  <tbody>
                    {maintenanceList
                      .filter((m) => matchesSearch(searchQuery, m.assetTag, m.maintenanceType, m.vendorOrTechnician, m.description, m.status) && matchesStatus(statusFilter, m.status))
                      .map((m) => (
                      <tr key={m.id}>
                        <td>{m.id}</td><td>{m.assetTag}</td><td>{m.maintenanceType}</td><td>{m.cost}</td><td><StatusBadge value={m.status} /></td>
                        <td>{m.status !== 'COMPLETED' && <button type="button" className="btn btn-success btn-sm" onClick={() => completeMaintenance(m.id)}>{t('completeBtn')}</button>}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </SectionCard>
          )}

          {(isStore || isFinance) && (
            <SectionCard title={t('calculateDepreciation')}>
              <form onSubmit={calculateDepreciation} className="form-grid">
                <div className="field"><label>{t('assetId')}</label><input type="number" min="1" value={depForm.assetId} onChange={(e) => setDepForm({ ...depForm, assetId: e.target.value })} required /></div>
                <div className="field"><label>{t('fiscalYear')}</label><input type="number" value={depForm.fiscalYear} onChange={(e) => setDepForm({ ...depForm, fiscalYear: e.target.value })} required /></div>
                <div className="field"><label>{t('periodStart')}</label><input type="date" value={depForm.periodStart} onChange={(e) => setDepForm({ ...depForm, periodStart: e.target.value })} required /></div>
                <div className="field"><label>{t('periodEnd')}</label><input type="date" value={depForm.periodEnd} onChange={(e) => setDepForm({ ...depForm, periodEnd: e.target.value })} required /></div>
                <div className="field">
                  <label>{t('method')}</label>
                  <select value={depForm.method} onChange={(e) => setDepForm({ ...depForm, method: e.target.value })}>
                    <option value="STRAIGHT_LINE">STRAIGHT_LINE</option>
                    <option value="DECLINING_BALANCE">DECLINING_BALANCE</option>
                  </select>
                </div>
                <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('calculateBtn')}</button></div>
              </form>
              {depResult && (
                <div className="muted" style={{ marginTop: 10 }}>
                  {depResult.assetTag}: {depResult.openingValue} → {depResult.depreciationAmount} → <strong>{depResult.closingBookValue}</strong>
                </div>
              )}
            </SectionCard>
          )}

          <SectionCard title={t('compensationRecords')}>
            {(isStore || isFinance) && (
              <form onSubmit={assessCompensation} className="form-grid" style={{ marginBottom: 12 }}>
                <div className="field"><label>{t('assetId')}</label><input type="number" min="1" value={compForm.assetId} onChange={(e) => setCompForm({ ...compForm, assetId: e.target.value })} required /></div>
                <div className="field"><label>{t('responsibleUserId')}</label><input type="number" min="1" value={compForm.responsibleUserId} onChange={(e) => setCompForm({ ...compForm, responsibleUserId: e.target.value })} required /></div>
                <div className="field">
                  <label>{t('reason')}</label>
                  <select value={compForm.reason} onChange={(e) => setCompForm({ ...compForm, reason: e.target.value })}>
                    <option value="DAMAGE">{tStatus('DAMAGED')}</option>
                    <option value="LOSS">{tStatus('LOST')}</option>
                    <option value="SHORTAGE">SHORTAGE</option>
                  </select>
                </div>
                <div className="field"><label>{t('amount')}</label><input type="number" min="0.01" step="0.01" value={compForm.assessedAmount} onChange={(e) => setCompForm({ ...compForm, assessedAmount: e.target.value })} required /></div>
                <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('assessCompBtn')}</button></div>
              </form>
            )}
            <div className="table-wrap">
              <table>
                <thead><tr><th>{t('id')}</th><th>{t('assetTag')}</th><th>{t('holderLabel')}</th><th>{t('assessedPaidCol')}</th><th>{t('status')}</th><th /></tr></thead>
                <tbody>
                  {compensations
                    .filter((c) => matchesSearch(searchQuery, c.assetTag, c.reason, c.responsibleUsername, c.status) && matchesStatus(statusFilter, c.status))
                    .map((c) => (
                    <tr key={c.id}>
                      <td>{c.id}</td><td>{c.assetTag} ({c.reason})</td><td>{c.responsibleUsername}</td>
                      <td>{c.assessedAmount} / {c.paidAmount}</td><td><StatusBadge value={c.status} /></td>
                      <td className="btn-row">
                        {isFinance && (c.status === 'ASSESSED' || c.status === 'PARTIALLY_PAID') && (
                          <button type="button" className="btn btn-success btn-sm" onClick={() => payOrWaiveComp(c, false)}>{t('payRemainingBtn')}</button>
                        )}
                        {isDean && (c.status === 'ASSESSED' || c.status === 'PARTIALLY_PAID') && (
                          <button type="button" className="btn btn-secondary btn-sm" onClick={() => payOrWaiveComp(c, true)}>{t('waiveBtn')}</button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </SectionCard>

          {(isStore || isDean) && (
            <SectionCard title={t('annualStockTaking')}>
              {isStore && (
                <>
                  <form onSubmit={createStockTaking} className="form-grid" style={{ marginBottom: 12 }}>
                    <div className="field"><label>{t('fiscalYear')}</label><input type="number" value={stForm.fiscalYear} onChange={(e) => setStForm({ ...stForm, fiscalYear: e.target.value })} required /></div>
                    <div className="field"><label>{t('remarks')}</label><input value={stForm.remarks} onChange={(e) => setStForm({ ...stForm, remarks: e.target.value })} /></div>
                    <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('startSessionBtn')}</button></div>
                  </form>
                  <form onSubmit={recordStockCounts} className="form-grid" style={{ marginBottom: 12 }}>
                    <div className="field"><label>{t('sessionId')}</label><input type="number" min="1" value={stCountForm.sessionId} onChange={(e) => setStCountForm({ ...stCountForm, sessionId: e.target.value })} required /></div>
                    <div className="field">
                      <label>{t('itemLabel')}</label>
                      <select value={stCountForm.itemId} onChange={(e) => setStCountForm({ ...stCountForm, itemId: e.target.value })} required>
                        <option value="">{t('selectItem')}</option>
                        {items.map((i) => <option key={i.id} value={i.id}>{i.itemCode} - {i.name}</option>)}
                      </select>
                    </div>
                    <div className="field">
                      <label>{t('shelf')}</label>
                      <select value={stCountForm.shelfId} onChange={(e) => setStCountForm({ ...stCountForm, shelfId: e.target.value })} required>
                        <option value="">{t('selectActiveShelf')}</option>
                        {shelves.filter((s) => s.status === 'ACTIVE').map((s) => <option key={s.id} value={s.id}>{s.shelfCode}</option>)}
                      </select>
                    </div>
                    <div className="field"><label>{t('countedQty')}</label><input type="number" min="0" step="0.01" value={stCountForm.countedQuantity} onChange={(e) => setStCountForm({ ...stCountForm, countedQuantity: e.target.value })} required /></div>
                    <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn btn-secondary">{t('recordCountBtn')}</button></div>
                  </form>
                </>
              )}
              <div className="table-wrap">
                <table>
                  <thead><tr><th>{t('id')}</th><th>{t('code')}</th><th>{t('year')}</th><th>{t('status')}</th><th>{t('actions')}</th></tr></thead>
                  <tbody>
                    {stockTakings
                      .filter((s) => matchesSearch(searchQuery, s.sessionCode, s.fiscalYear, s.status) && matchesStatus(statusFilter, s.status))
                      .map((s) => (
                      <tr key={s.id}>
                        <td>{s.id}</td><td><strong>{s.sessionCode}</strong></td><td>{s.fiscalYear}</td><td><StatusBadge value={s.status} /></td>
                        <td className="btn-row">
                          {isStore && (s.status === 'PLANNED' || s.status === 'IN_PROGRESS') && (
                            <button type="button" className="btn btn-sm" onClick={() => stockTakingAction(s.id, 'complete')}>{t('completeBtn')}</button>
                          )}
                          {isDean && s.status === 'COMPLETED' && (
                            <button type="button" className="btn btn-success btn-sm" onClick={() => stockTakingAction(s.id, 'approve', { applyInventoryAdjustments: true, remarks: 'Approved' })}>
                              {t('approveAdjustBtn')}
                            </button>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </SectionCard>
          )}
        </>
      )}

      {tab === 'workshop' && (
        <>
          {isShop && (
            <SectionCard title={t('recordWorkshopIssue')}>
              <form onSubmit={createWorkshopTx} className="form-grid">
                <div className="field">
                  <label>{t('borrowerType')}</label>
                  <select value={wsForm.borrowerType} onChange={(e) => setWsForm({ ...wsForm, borrowerType: e.target.value })}>
                    <option value="STUDENT">STUDENT</option>
                    <option value="TRAINER">TRAINER</option>
                  </select>
                </div>
                <div className="field"><label>{t('borrowerName')}</label><input value={wsForm.borrowerName} onChange={(e) => setWsForm({ ...wsForm, borrowerName: e.target.value })} required /></div>
                <div className="field"><label>{t('borrowerId')}</label><input value={wsForm.borrowerIdNumber} onChange={(e) => setWsForm({ ...wsForm, borrowerIdNumber: e.target.value })} /></div>
                <div className="field">
                  <label>{t('itemLabel')}</label>
                  <select value={wsForm.itemId} onChange={(e) => setWsForm({ ...wsForm, itemId: e.target.value })} required>
                    <option value="">{t('selectItem')}</option>
                    {items.map((i) => <option key={i.id} value={i.id}>{i.itemCode} - {i.name}</option>)}
                  </select>
                </div>
                <div className="field"><label>{t('qtyLabel')}</label><input type="number" step="0.01" min="0.01" value={wsForm.quantityRequested} onChange={(e) => setWsForm({ ...wsForm, quantityRequested: e.target.value })} /></div>
                <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('issueWorkshopBtn')}</button></div>
              </form>
            </SectionCard>
          )}

          <SectionCard title={t('workshopTransactions')}>
            <div className="table-wrap">
              <table>
                <thead><tr><th>{t('txNo')}</th><th>{t('borrowerCol')}</th><th>{t('itemLabel')}</th><th>{t('qtyIssuedReturned')}</th><th>{t('status')}</th><th>{t('actions')}</th></tr></thead>
                <tbody>
                  {workshopTx
                    .filter((w) => matchesSearch(searchQuery, w.transactionNumber, w.borrowerName, w.borrowerType, w.itemCode, w.itemName, w.status) && matchesStatus(statusFilter, w.status))
                    .map((w) => (
                    <tr key={w.id}>
                      <td><strong>{w.transactionNumber}</strong></td>
                      <td>{w.borrowerName} ({w.borrowerType})</td>
                      <td>{w.itemCode} - {w.itemName}</td>
                      <td>{w.quantityIssued} / {w.quantityReturned}</td>
                      <td><StatusBadge value={w.status} /></td>
                      <td>
                        {isShop && (w.status === 'ISSUED' || w.status === 'PARTIALLY_RETURNED') && (
                          <button type="button" className="btn btn-success btn-sm" onClick={() => returnWorkshop(w.id, w.quantityIssued - w.quantityReturned)}>
                            {t('returnFullBtn')}
                          </button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </SectionCard>
        </>
      )}

      {tab === 'clearances' && (
        <>
          <SectionCard title={t('clearanceLookup')}>
            <form onSubmit={lookupClearanceCard} className="btn-row">
              <input
                type="number"
                min="1"
                placeholder={t('employeeUserIdPlaceholder')}
                value={clrEmployeeId}
                onChange={(e) => setClrEmployeeId(e.target.value)}
                style={{ padding: '8px 10px', border: '1px solid #cbd5e1', borderRadius: 7 }}
                required
              />
              <button type="submit" className="btn">{t('viewUserCardBtn')}</button>
              {isStore && clrEmployeeId && (
                <button type="button" className="btn btn-success" onClick={verifyClearance}>{t('verifyClearanceBtn')}</button>
              )}
            </form>
            {userCard && (
              <div style={{ marginTop: 12 }}>
                <strong>{userCard.fullName}</strong> (@{userCard.username}, {tRole(userCard.role)}) · {t('assignedAssetsLabel')}: {userCard.activeAssignedAssetsCount} · {t('unsettledCompCol')}: {userCard.unsettledCompensationTotal}
              </div>
            )}
          </SectionCard>

          <SectionCard title={t('clearanceRecords')}>
            <div className="table-wrap">
              <table>
                <thead><tr><th>{t('clearanceNo')}</th><th>{t('employeeCol')}</th><th>{t('unreturnedAssetsCol')}</th><th>{t('unsettledCompCol')}</th><th>{t('status')}</th></tr></thead>
                <tbody>
                  {clearances
                    .filter((c) => matchesSearch(searchQuery, c.clearanceNumber, c.employeeFullName, c.employeeUsername, c.status) && matchesStatus(statusFilter, c.status))
                    .map((c) => (
                    <tr key={c.id}>
                      <td><strong>{c.clearanceNumber}</strong></td>
                      <td>{c.employeeFullName} ({c.employeeUsername})</td>
                      <td>{c.unreturnedAssetsCount}</td>
                      <td>{c.unsettledCompensationAmount}</td>
                      <td><StatusBadge value={c.status} /></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </SectionCard>
        </>
      )}

      {tab === 'committee' && (
        <>
          {(user.role === 'DEPARTMENT_HEAD' || isStore) && (
            <SectionCard title={t('requestDisposalTitle')}>
              <form onSubmit={createDisposal} className="form-grid">
                <div className="field"><label>{t('assetId')}</label><input type="number" min="1" value={disposalForm.assetId} onChange={(e) => setDisposalForm({ ...disposalForm, assetId: e.target.value })} required /></div>
                <div className="field">
                  <label>{t('recommendedAction')}</label>
                  <select value={disposalForm.recommendedAction} onChange={(e) => setDisposalForm({ ...disposalForm, recommendedAction: e.target.value })}>
                    <option value="MAINTENANCE">MAINTENANCE</option>
                    <option value="DISPOSAL">DISPOSAL</option>
                    <option value="WRITE_OFF">WRITE_OFF</option>
                  </select>
                </div>
                <div className="field"><label>{t('notes')}</label><input value={disposalForm.technicalReportSummary} onChange={(e) => setDisposalForm({ ...disposalForm, technicalReportSummary: e.target.value })} /></div>
                <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('submitRequestBtn')}</button></div>
              </form>
            </SectionCard>
          )}

          <SectionCard title={t('disposalRequests')}>
            <div className="table-wrap">
              <table>
                <thead><tr><th>{t('disposalNo')}</th><th>{t('assetTag')}</th><th>{t('recommendedAction')}</th><th>{t('status')}</th><th>{t('actions')}</th></tr></thead>
                <tbody>
                  {disposals
                    .filter((d) => matchesSearch(searchQuery, d.disposalNumber, d.assetTag, d.assetItemName, d.recommendedAction, d.status) && matchesStatus(statusFilter, d.status))
                    .map((d) => (
                    <tr key={d.id}>
                      <td><strong>{d.disposalNumber}</strong></td>
                      <td>{d.assetTag} ({d.assetItemName})</td>
                      <td><StatusBadge value={d.recommendedAction} /></td>
                      <td><StatusBadge value={d.status} /></td>
                      <td className="btn-row">
                        {isCommittee && d.status === 'REQUESTED' && (
                          <button type="button" className="btn btn-sm" onClick={() => disposalStep(d.id, 'evaluate', { recommendedAction: d.recommendedAction, technicalReportSummary: 'Evaluated' })}>
                            {t('evaluateBtn')}
                          </button>
                        )}
                        {isDean && d.status === 'EVALUATED' && (
                          <button type="button" className="btn btn-success btn-sm" onClick={() => disposalStep(d.id, 'decision', { approve: true, comment: 'Approved' })}>
                            {t('deanApproveBtn')}
                          </button>
                        )}
                        {isStore && d.status === 'DEAN_APPROVED' && (
                          <button type="button" className="btn btn-sm" onClick={() => disposalStep(d.id, 'execute')}>
                            {t('executeBtn')}
                          </button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </SectionCard>

          <SectionCard title={t('technicalInspections')}>
            <div className="table-wrap">
              <table>
                <thead><tr><th>{t('inspectionNo')}</th><th>{t('colType')}</th><th>{t('outcomeCol')}</th><th>{t('date')}</th><th>{t('summaryCol')}</th></tr></thead>
                <tbody>
                  {inspections
                    .filter((insp) => matchesSearch(searchQuery, insp.inspectionNumber, insp.inspectionType, insp.outcome, insp.technicalReport) && matchesStatus(statusFilter, insp.outcome))
                    .map((insp) => (
                    <tr key={insp.id}>
                      <td><strong>{insp.inspectionNumber}</strong></td>
                      <td>{insp.inspectionType}</td>
                      <td><StatusBadge value={insp.outcome} /></td>
                      <td>{insp.inspectionDate}</td>
                      <td>{insp.technicalReport}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </SectionCard>
        </>
      )}
    </div>
  )
}
