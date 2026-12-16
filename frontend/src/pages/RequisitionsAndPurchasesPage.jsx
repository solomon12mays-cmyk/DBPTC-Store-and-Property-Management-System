import { useEffect, useState } from 'react'
import { apiRequest } from '../api/client'
import { useConfirm } from '../components/ConfirmContext'
import { FeedbackBanner, SectionCard, StatusBadge } from '../components/UiPrimitives'
import { useI18n } from '../i18n/I18nContext'
import { countWords, matchesSearch, matchesStatus } from '../utils/formatters'

export function RequisitionsAndPurchasesPage({ user, searchQuery = '', statusFilter = 'ALL', refreshTick = 0 }) {
  const { lang, t, tRole, tWorkflowStep } = useI18n()
  const { confirmDelete } = useConfirm()
  const [tab, setTab] = useState('requisitions')
  const [feedback, setFeedback] = useState(null)
  const [reloadTick, setReloadTick] = useState(0)
  const [requisitions, setRequisitions] = useState([])
  const [purchases, setPurchases] = useState([])
  const [items, setItems] = useState([])
  const [workflowSteps, setWorkflowSteps] = useState([])
  const [comments, setComments] = useState({})
  const [historyByReq, setHistoryByReq] = useState({})

  const [selectedConsolidateIds, setSelectedConsolidateIds] = useState([])
  const [consolidatePurpose, setConsolidatePurpose] = useState('')
  const [reqForm, setReqForm] = useState({ requisitionType: 'MATERIAL', purpose: '', itemId: '', requestedQuantity: 1, submitImmediately: true })
  const [purchaseForm, setPurchaseForm] = useState({ sourceRequisitionId: '', justification: '', itemId: '', requestedQuantity: 1, estimatedUnitCost: 100, submitImmediately: true })

  const canCreateReq = ['STREAM', 'SHOP_ASSISTANT', 'DEPARTMENT_HEAD'].includes(user.role)
  const isDeptHead = user.role === 'DEPARTMENT_HEAD'
  const isDean = user.role === 'DEAN'
  const isFinance = user.role === 'FINANCE_OFFICER'
  const isStore = user.role === 'STORE_OFFICER'

  useEffect(() => {
    let active = true
    Promise.all([
      apiRequest('/api/requisitions?size=50'),
      apiRequest('/api/items?size=50'),
      apiRequest('/api/approvals/workflow-config/REQUISITION'),
      isFinance || isDean || isStore ? apiRequest('/api/purchases?size=30') : Promise.resolve(null),
    ])
      .then(([reqPage, itemPage, wf, purPage]) => {
        if (!active) return
        setRequisitions(reqPage?.content || [])
        setItems(itemPage?.content || [])
        setWorkflowSteps((wf?.steps || []).slice().sort((a, b) => a.stepOrder - b.stepOrder))
        setPurchases(purPage?.content || [])
      })
      .catch((err) => {
        if (active) setFeedback({ type: 'error', message: err.message })
      })
    return () => {
      active = false
    }
  }, [isDean, isFinance, isStore, reloadTick, refreshTick])

  function reload() {
    setReloadTick((tck) => tck + 1)
  }

  async function createRequisition(e) {
    e.preventDefault()
    try {
      const created = await apiRequest('/api/requisitions', {
        method: 'POST',
        body: {
          requisitionType: reqForm.requisitionType,
          purpose: reqForm.purpose,
          submitImmediately: reqForm.submitImmediately,
          items: [{ itemId: Number(reqForm.itemId), requestedQuantity: Number(reqForm.requestedQuantity) }],
        },
      })
      setFeedback({ type: 'success', message: `${created.requisitionNumber} — OK` })
      setReqForm({ ...reqForm, purpose: '' })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function consolidateRequisitions(e) {
    e.preventDefault()
    if (selectedConsolidateIds.length === 0) {
      return
    }
    try {
      const created = await apiRequest('/api/requisitions/consolidate', {
        method: 'POST',
        body: {
          requisitionIds: selectedConsolidateIds,
          purpose: consolidatePurpose,
        },
      })
      setFeedback({ type: 'success', message: `${created.requisitionNumber} — OK` })
      setSelectedConsolidateIds([])
      setConsolidatePurpose('')
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function cancelRequisition(id, reqNumber = '') {
    const ok = await confirmDelete({ targetLabel: reqNumber || `#${id}` })
    if (!ok) return
    try {
      await apiRequest(`/api/requisitions/${id}/cancel`, { method: 'POST' })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function runApprovalAction(reqId, endpoint, body) {
    try {
      await apiRequest(`/api/approvals/requisitions/${reqId}/${endpoint}`, { method: 'POST', body })
      setFeedback({ type: 'success', message: `#${reqId} — OK` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function loadHistory(reqId) {
    try {
      const history = await apiRequest(`/api/approvals/requisitions/${reqId}/history`)
      setHistoryByReq((prev) => ({ ...prev, [reqId]: history || [] }))
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function createPurchase(e) {
    e.preventDefault()
    try {
      const created = await apiRequest('/api/purchases', {
        method: 'POST',
        body: {
          sourceRequisitionId: purchaseForm.sourceRequisitionId ? Number(purchaseForm.sourceRequisitionId) : null,
          justification: purchaseForm.justification,
          submitImmediately: purchaseForm.submitImmediately,
          items: [{
            itemId: Number(purchaseForm.itemId),
            requestedQuantity: Number(purchaseForm.requestedQuantity),
            estimatedUnitCost: Number(purchaseForm.estimatedUnitCost),
          }],
        },
      })
      setFeedback({ type: 'success', message: `${created.purchaseNumber} — OK` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function purchaseAction(id, endpoint, body = null, method = 'POST') {
    try {
      await apiRequest(`/api/purchases/${id}/${endpoint}`, { method, body })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  function toggleConsolidateId(id) {
    setSelectedConsolidateIds((prev) =>
      prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id],
    )
  }

  return (
    <div>
      <FeedbackBanner feedback={feedback} onDismiss={() => setFeedback(null)} />

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'requisitions' ? 'active' : ''}`} onClick={() => setTab('requisitions')}>
          {t('tabRequisitions')}
        </button>
        {(isFinance || isDean || isStore) && (
          <button type="button" className={`tab-btn ${tab === 'purchases' ? 'active' : ''}`} onClick={() => setTab('purchases')}>
            {t('tabPurchases')}
          </button>
        )}
      </div>

      {tab === 'requisitions' && (
        <>
          {workflowSteps.length > 0 && (
            <SectionCard title={t('activeInstitutionalWorkflow')}>
              <div className="btn-row" style={{ flexWrap: 'wrap' }}>
                {workflowSteps.filter((s) => s.enabled).map((s, i) => (
                  <span key={s.stepKey} className="badge badge-info" style={{ padding: '5px 10px' }}>
                    {i + 1}. {tWorkflowStep(s.stepKey, s.stepName)} ({tRole(s.assignedRole)}
                    {s.hasAvailabilityBranch
                      ? ` · ${lang === 'am' ? 'አዎ' : 'YES'}→${tWorkflowStep(s.yesNextStepKey || 'FINANCE_VERIFICATION')} / ${lang === 'am' ? 'የለም' : 'NO'}→${tWorkflowStep(s.noNextStepKey || 'PURCHASE_REQUISITION')}`
                      : ''}
                    )
                  </span>
                ))}
              </div>
            </SectionCard>
          )}

          {canCreateReq && (
            <SectionCard title={t('newRequisitionTitle')}>
              <form onSubmit={createRequisition} className="form-grid">
                <div className="field">
                  <label>{t('colType')}</label>
                  <select value={reqForm.requisitionType} onChange={(e) => setReqForm({ ...reqForm, requisitionType: e.target.value })}>
                    <option value="MATERIAL">{lang === 'am' ? 'አላቂ እቃ (MATERIAL)' : 'MATERIAL'}</option>
                    <option value="EQUIPMENT">{lang === 'am' ? 'መሳሪያ / ቋሚ ንብረት (EQUIPMENT)' : 'EQUIPMENT'}</option>
                  </select>
                </div>
                <div className="field">
                  <label>{t('itemLabel')}</label>
                  <select value={reqForm.itemId} onChange={(e) => setReqForm({ ...reqForm, itemId: e.target.value })} required>
                    <option value="">{t('selectItem')}</option>
                    {items.map((i) => <option key={i.id} value={i.id}>{i.itemCode} - {i.name}</option>)}
                  </select>
                </div>
                <div className="field"><label>{t('quantity')}</label><input type="number" step="0.01" min="0.01" value={reqForm.requestedQuantity} onChange={(e) => setReqForm({ ...reqForm, requestedQuantity: e.target.value })} required /></div>
                <div className="field"><label>{t('purpose')}</label><input value={reqForm.purpose} onChange={(e) => setReqForm({ ...reqForm, purpose: e.target.value })} required /></div>
                <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('createSubmitBtn')}</button></div>
              </form>
            </SectionCard>
          )}

          {isDeptHead && (
            <SectionCard title={t('consolidateTitle')}>
              <form onSubmit={consolidateRequisitions} className="form-grid">
                <div className="field">
                  <label>{t('consolidatedPurpose')}</label>
                  <input value={consolidatePurpose} onChange={(e) => setConsolidatePurpose(e.target.value)} placeholder={t('consolidatedPlaceholder')} required />
                </div>
                <div className="field" style={{ justifyContent: 'flex-end' }}>
                  <button type="submit" className="btn" disabled={selectedConsolidateIds.length === 0}>
                    {t('consolidateSelected')} ({selectedConsolidateIds.length})
                  </button>
                </div>
              </form>
            </SectionCard>
          )}

          <SectionCard title={t('requisitionsWorkflow')}>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    {isDeptHead && <th>{t('pickCol')}</th>}
                    <th>{t('numberCol')}</th>
                    <th>{t('requesterDeptCol')}</th>
                    <th>{t('purposeItemsCol')}</th>
                    <th>{t('status')}</th>
                    <th>{t('decisionCommentCol')}</th>
                    <th>{t('actions')}</th>
                  </tr>
                </thead>
                <tbody>
                  {requisitions
                    .filter((r) =>
                      matchesSearch(
                        searchQuery,
                        r.requisitionNumber,
                        r.requisitionType,
                        r.requestedByUsername,
                        r.departmentCode,
                        r.streamCode,
                        r.purpose,
                        r.status,
                        ...(r.items || []).flatMap((it) => [it.itemCode, it.itemName]),
                      ) && matchesStatus(statusFilter, r.status),
                    )
                    .map((r) => {
                    const comment = comments[r.id] || ''
                    const words = countWords(comment)
                    const stepByKey = Object.fromEntries(workflowSteps.map((s) => [s.stepKey, s]))
                    const deptStep = stepByKey.DEPT_HEAD_REVIEW
                    const deanStep = stepByKey.DEAN_APPROVAL
                    const availStep = stepByKey.STORE_AVAILABILITY_CHECK
                    const finVerifyStep = stepByKey.FINANCE_VERIFICATION
                    const finAuthStep = stepByKey.FINANCE_AUTHORIZATION

                    const canDeptReview = (!deptStep && isDeptHead) || (deptStep?.enabled && deptStep.assignedRole === user.role)
                    const canDeanApprove = (!deanStep && isDean) || (deanStep?.enabled && deanStep.assignedRole === user.role)
                    const canCheckAvail = (!availStep && isStore) || (availStep?.enabled && availStep.assignedRole === user.role)
                    const canFinVerify = (!finVerifyStep && isFinance) || (finVerifyStep?.enabled && finVerifyStep.assignedRole === user.role)
                    const canFinAuth = (!finAuthStep && isFinance) || (finAuthStep?.enabled && finAuthStep.assignedRole === user.role)

                    const anyUnchecked = r.items?.some((it) => it.availabilityStatus === 'UNCHECKED')
                    const allUnavailable = r.items?.length > 0 && r.items.every((it) => it.availabilityStatus === 'UNAVAILABLE')
                    const anyShortage = r.items?.some((it) => it.availabilityStatus !== 'AVAILABLE')
                    const availabilityBadge = anyUnchecked
                      ? null
                      : allUnavailable
                        ? 'AVAILABILITY: NO (PURCHASE)'
                        : anyShortage
                          ? 'AVAILABILITY: PARTIAL'
                          : 'AVAILABILITY: YES'

                    return (
                      <tr key={r.id}>
                        {isDeptHead && (
                          <td>
                            {r.status === 'SUBMITTED' && !r.isConsolidated && (
                              <input
                                type="checkbox"
                                checked={selectedConsolidateIds.includes(r.id)}
                                onChange={() => toggleConsolidateId(r.id)}
                              />
                            )}
                          </td>
                        )}
                        <td><strong>{r.requisitionNumber}</strong><div className="muted">#{r.id} · {r.requisitionType}</div></td>
                        <td>{r.requestedByUsername}<div className="muted">{r.departmentCode}{r.streamCode ? ` / ${r.streamCode}` : ''}</div></td>
                        <td>
                          <div>{r.purpose}</div>
                          <div className="muted">
                            {r.items?.map((it) => `${it.itemCode}: ${it.requestedQuantity} (${it.outstandingQuantity})`).join(' | ')}
                          </div>
                          {historyByReq[r.id] && (
                            <div className="muted" style={{ marginTop: 4 }}>
                              {historyByReq[r.id].map((h) => `${h.stage}:${h.decision}(${h.actorUsername})`).join(' → ')}
                            </div>
                          )}
                        </td>
                        <td>
                          <StatusBadge value={r.status} />
                          {availabilityBadge && (
                            <div style={{ marginTop: 4 }}>
                              <StatusBadge value={availabilityBadge} />
                            </div>
                          )}
                        </td>
                        <td>
                          <input
                            style={{ width: '100%', minWidth: 180, padding: '5px 8px', border: '1px solid #cbd5e1', borderRadius: 6 }}
                            placeholder={t('commentInputPlaceholder')}
                            value={comment}
                            onChange={(e) => setComments({ ...comments, [r.id]: e.target.value })}
                          />
                          <div className="muted">{t('wordsLabel')}: {words}</div>
                        </td>
                        <td>
                          <div className="btn-row">
                            <button type="button" className="btn btn-secondary btn-sm" onClick={() => loadHistory(r.id)}>{t('historyBtn')}</button>
                            {canCreateReq && (r.status === 'DRAFT' || r.status === 'SUBMITTED') && (
                              <button type="button" className="btn btn-secondary btn-sm" onClick={() => cancelRequisition(r.id, r.requisitionNumber)}>{t('cancel')}</button>
                            )}
                            {canDeptReview && r.status === 'SUBMITTED' && (
                              <>
                                <button type="button" className="btn btn-success btn-sm" onClick={() => runApprovalAction(r.id, 'department-review', { action: 'FORWARD', comment })}>{t('forwardBtn')}</button>
                                {(deptStep?.canReject ?? true) && (
                                  <button type="button" className="btn btn-danger btn-sm" onClick={() => runApprovalAction(r.id, 'department-review', { action: 'REJECT', comment })}>{t('rejectBtn')}</button>
                                )}
                              </>
                            )}
                            {canDeanApprove && (r.status === 'DEPT_HEAD_REVIEWED' || r.status === 'CONSOLIDATED' || (deptStep && !deptStep.enabled && r.status === 'SUBMITTED')) && (
                              <>
                                <button type="button" className="btn btn-success btn-sm" onClick={() => runApprovalAction(r.id, 'dean-decision', { action: 'APPROVE', comment })}>{t('approve')}</button>
                                {(deanStep?.canReject ?? true) && (
                                  <button type="button" className="btn btn-danger btn-sm" onClick={() => runApprovalAction(r.id, 'dean-decision', { action: 'REJECT', comment })}>{t('rejectBtn')}</button>
                                )}
                              </>
                            )}
                            {canCheckAvail && (r.status === 'DEAN_APPROVED' || r.status === 'FINANCE_VERIFIED') && (
                              <button type="button" className="btn btn-sm" onClick={() => runApprovalAction(r.id, 'availability-check', { comment })}>{t('checkStockBtn')}</button>
                            )}
                            {isFinance && r.status === 'DEAN_APPROVED' && (
                              <button type="button" className="btn btn-secondary btn-sm" onClick={() => runApprovalAction(r.id, 'request-stock-verification', { comment })}>{t('requestVerifyBtn')}</button>
                            )}
                            {isStore && r.status === 'DEAN_APPROVED' && (
                              <button type="button" className="btn btn-secondary btn-sm" onClick={() => runApprovalAction(r.id, 'respond-stock-verification', { comment })}>{t('respondVerifyBtn')}</button>
                            )}
                            {canFinVerify && r.status === 'DEAN_APPROVED' && (
                              <button type="button" className="btn btn-sm" onClick={() => runApprovalAction(r.id, 'finance-verify', { comment })}>{t('financeVerifyBtn')}</button>
                            )}
                            {canFinAuth && (r.status === 'FINANCE_VERIFIED' || (finVerifyStep && !finVerifyStep.enabled && r.status === 'DEAN_APPROVED')) && (
                              <button type="button" className="btn btn-success btn-sm" onClick={() => runApprovalAction(r.id, 'finance-authorize', { comment })}>{t('authorizeIssueBtn')}</button>
                            )}
                          </div>
                        </td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          </SectionCard>
        </>
      )}

      {tab === 'purchases' && (isFinance || isDean || isStore) && (
        <>
          {isFinance && (
            <SectionCard title={t('initiatePurchaseTitle')}>
              <form onSubmit={createPurchase} className="form-grid">
                <div className="field"><label>{t('sourceReqIdOptional')}</label><input type="number" value={purchaseForm.sourceRequisitionId} onChange={(e) => setPurchaseForm({ ...purchaseForm, sourceRequisitionId: e.target.value })} /></div>
                <div className="field">
                  <label>{t('itemLabel')}</label>
                  <select value={purchaseForm.itemId} onChange={(e) => setPurchaseForm({ ...purchaseForm, itemId: e.target.value })} required>
                    <option value="">{t('selectItem')}</option>
                    {items.map((i) => <option key={i.id} value={i.id}>{i.itemCode} - {i.name}</option>)}
                  </select>
                </div>
                <div className="field"><label>{t('qtyLabel')}</label><input type="number" step="0.01" min="0.01" value={purchaseForm.requestedQuantity} onChange={(e) => setPurchaseForm({ ...purchaseForm, requestedQuantity: e.target.value })} required /></div>
                <div className="field"><label>{t('estUnitCost')}</label><input type="number" step="0.01" min="0" value={purchaseForm.estimatedUnitCost} onChange={(e) => setPurchaseForm({ ...purchaseForm, estimatedUnitCost: e.target.value })} required /></div>
                <div className="field"><label>{t('justification')}</label><input value={purchaseForm.justification} onChange={(e) => setPurchaseForm({ ...purchaseForm, justification: e.target.value })} required /></div>
                <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('createPurchaseBtn')}</button></div>
              </form>
            </SectionCard>
          )}

          <SectionCard title={t('purchaseRequisitions')}>
            <div className="table-wrap">
              <table>
                <thead><tr><th>{t('numberCol')}</th><th>{t('justification')}</th><th>{t('estTotalCol')}</th><th>{t('budgetSourceCol')}</th><th>{t('status')}</th><th>{t('actions')}</th></tr></thead>
                <tbody>
                  {purchases
                    .filter((p) => matchesSearch(searchQuery, p.purchaseNumber, p.justification, p.budgetSource, p.status) && matchesStatus(statusFilter, p.status))
                    .map((p) => (
                    <tr key={p.id}>
                      <td><strong>{p.purchaseNumber}</strong></td>
                      <td>{p.justification}</td>
                      <td>{p.estimatedTotal}</td>
                      <td>{p.budgetSource || '-'}</td>
                      <td><StatusBadge value={p.status} /></td>
                      <td>
                        <div className="btn-row">
                          {isFinance && p.status === 'DRAFT' && <button type="button" className="btn btn-sm" onClick={() => purchaseAction(p.id, 'submit')}>{t('submit')}</button>}
                          {isDean && p.status === 'SUBMITTED' && (
                            <>
                              <button type="button" className="btn btn-success btn-sm" onClick={() => purchaseAction(p.id, 'decision', { action: 'APPROVE', comment: 'Approved' })}>{t('approve')}</button>
                              <button type="button" className="btn btn-sm" onClick={() => purchaseAction(p.id, 'authorize-budget', { budgetSource: 'GOV-RECURRENT-2026', comment: 'Budget authorized' })}>{t('authBudgetBtn')}</button>
                            </>
                          )}
                          {isFinance && p.status === 'DEAN_APPROVED' && (
                            <button type="button" className="btn btn-sm" onClick={() => purchaseAction(p.id, 'order')}>{t('markOrderedBtn')}</button>
                          )}
                        </div>
                      </td>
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
