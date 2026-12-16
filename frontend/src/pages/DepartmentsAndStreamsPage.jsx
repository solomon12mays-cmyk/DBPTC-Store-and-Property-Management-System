import { useEffect, useMemo, useState } from 'react'
import { apiRequest } from '../api/client'
import { FeedbackBanner, SectionCard, StatusBadge } from '../components/UiPrimitives'
import { useI18n } from '../i18n/I18nContext'
import { formatDateTime, matchesSearch, matchesStatus } from '../utils/formatters'

export function DepartmentsAndStreamsPage({ user, searchQuery = '', statusFilter = 'ALL', refreshTick = 0 }) {
  const { lang, t, tRole } = useI18n()
  const [departments, setDepartments] = useState([])
  const [streams, setStreams] = useState([])
  const [users, setUsers] = useState([])
  const [headRequests, setHeadRequests] = useState([])
  const [lockRequests, setLockRequests] = useState([])
  const [activeLocks, setActiveLocks] = useState([])
  const [search, setSearch] = useState('')
  const [staffDrafts, setStaffDrafts] = useState({})
  const [deptProperty, setDeptProperty] = useState(null)
  const [feedback, setFeedback] = useState(null)
  const [loading, setLoading] = useState(false)
  const [reloadTick, setReloadTick] = useState(0)

  const [headForm, setHeadForm] = useState({
    departmentId: '',
    mode: 'existing',
    proposedUserId: '',
    proposedUsername: '',
    proposedEmail: '',
    proposedFullName: '',
    proposedFatherName: '',
    previousHeadAction: 'DEACTIVATE',
    previousHeadNewStreamId: '',
    reason: '',
  })

  const [lockForm, setLockForm] = useState({
    requestType: 'LOCK',
    scopeType: 'MODULE',
    targetModule: 'STORE_OPERATIONS',
    targetDepartmentId: '',
    targetUserId: '',
    letterReference: '',
    letterSummary: '',
  })
  const [letterFile, setLetterFile] = useState(null)

  const isDean = user.role === 'DEAN'

  useEffect(() => {
    let active = true
    const calls = [
      apiRequest('/api/departments?size=200'),
      apiRequest('/api/streams?size=200'),
    ]
    if (isDean) {
      calls.push(apiRequest('/api/users?size=200'))
      calls.push(apiRequest('/api/department-head-requests?size=50'))
      calls.push(apiRequest('/api/system-locks/requests?size=30'))
      calls.push(apiRequest('/api/system-locks?activeOnly=true&size=30'))
    }
    Promise.all(calls)
      .then(([deptPage, streamPage, userPage, reqPage, lkReqPage, lkPage]) => {
        if (!active) return
        setDepartments(deptPage?.content || [])
        setStreams(streamPage?.content || [])
        if (isDean) {
          setUsers(userPage?.content || [])
          setHeadRequests(reqPage?.content || [])
          setLockRequests(lkReqPage?.content || [])
          setActiveLocks(lkPage?.content || [])
        }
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
  }, [isDean, reloadTick, refreshTick])

  function reload() {
    setLoading(true)
    setReloadTick((tck) => tck + 1)
  }

  const streamsByDept = useMemo(() => {
    const map = new Map()
    for (const s of streams) {
      if (!map.has(s.departmentId)) map.set(s.departmentId, [])
      map.get(s.departmentId).push(s)
    }
    return map
  }, [streams])

  const term = search.trim().toLowerCase()
  const headerTerm = searchQuery.trim().toLowerCase()

  const filteredDepartments = useMemo(() => {
    return departments.filter((d) => {
      const childStreams = streamsByDept.get(d.id) || []
      const matchStr = [
        d.code,
        d.name,
        d.description,
        ...childStreams.flatMap((s) => [s.code, s.name]),
      ]
      const localOk = !term || matchesSearch(term, ...matchStr)
      const headerOk = !headerTerm || matchesSearch(headerTerm, ...matchStr)
      const statusOk = matchesStatus(statusFilter, d.active ? 'ACTIVE' : 'INACTIVE')
      return localOk && headerOk && statusOk
    })
  }, [departments, headerTerm, statusFilter, streamsByDept, term])

  const filteredStreams = useMemo(() => {
    return streams.filter((s) => {
      const fields = [s.code, s.name, s.departmentCode, s.departmentName, s.description]
      return (!term || matchesSearch(term, ...fields))
        && (!headerTerm || matchesSearch(headerTerm, ...fields))
        && matchesStatus(statusFilter, s.active ? 'ACTIVE' : 'INACTIVE')
    })
  }, [headerTerm, statusFilter, streams, term])

  const totalStaff = useMemo(
    () => departments.reduce((acc, d) => acc + (Number(d.staffCount) || 0), 0),
    [departments],
  )

  const activeHeadByDept = useMemo(() => {
    const map = new Map()
    for (const u of users) {
      if (u.role === 'DEPARTMENT_HEAD' && u.active && u.departmentId) {
        map.set(u.departmentId, u)
      }
    }
    return map
  }, [users])

  const eligibleCandidates = useMemo(
    () => users.filter((u) => u.active && !u.isLocked && !['SYSTEM_ADMIN', 'DEAN'].includes(u.role)),
    [users],
  )

  async function submitHeadChangeRequest(e) {
    e.preventDefault()
    setFeedback(null)
    try {
      const payload = {
        departmentId: Number(headForm.departmentId),
        proposedUserId: headForm.mode === 'existing' ? Number(headForm.proposedUserId) : null,
        proposedUsername: headForm.mode === 'new' ? headForm.proposedUsername : null,
        proposedEmail: headForm.mode === 'new' ? headForm.proposedEmail : null,
        proposedFullName: headForm.mode === 'new' ? headForm.proposedFullName : null,
        proposedFatherName: headForm.mode === 'new' ? headForm.proposedFatherName || null : null,
        previousHeadAction: headForm.previousHeadAction,
        previousHeadNewStreamId:
          headForm.previousHeadAction === 'REASSIGN_TO_STREAM' && headForm.previousHeadNewStreamId
            ? Number(headForm.previousHeadNewStreamId)
            : null,
        reason: headForm.reason,
      }
      const created = await apiRequest('/api/department-head-requests', {
        method: 'POST',
        body: payload,
      })
      setFeedback({ type: 'success', message: t('headChangeSubmittedMsg', { id: created.id }) })
      setHeadForm({
        departmentId: '',
        mode: 'existing',
        proposedUserId: '',
        proposedUsername: '',
        proposedEmail: '',
        proposedFullName: '',
        proposedFatherName: '',
        previousHeadAction: 'DEACTIVATE',
        previousHeadNewStreamId: '',
        reason: '',
      })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function submitLockRequest(e) {
    e.preventDefault()
    setFeedback(null)
    try {
      const payload = {
        requestType: lockForm.requestType,
        scopeType: lockForm.scopeType,
        targetModule: lockForm.scopeType === 'MODULE' ? lockForm.targetModule : null,
        targetDepartmentId: lockForm.scopeType === 'DEPARTMENT' && lockForm.targetDepartmentId ? Number(lockForm.targetDepartmentId) : null,
        targetUserId: lockForm.scopeType === 'USER' && lockForm.targetUserId ? Number(lockForm.targetUserId) : null,
        letterReference: lockForm.letterReference,
        letterSummary: lockForm.letterSummary,
      }
      const created = await apiRequest('/api/system-locks/requests', {
        method: 'POST',
        body: payload,
      })
      if (letterFile && created?.id) {
        const fd = new FormData()
        fd.append('file', letterFile)
        await apiRequest(`/api/system-locks/requests/${created.id}/letter`, {
          method: 'POST',
          body: fd,
        })
      }
      setFeedback({
        type: 'success',
        message: t('lockRequestSubmittedMsg', { id: created.id, ref: created.letterReference }),
      })
      setLockForm({
        requestType: 'LOCK',
        scopeType: 'MODULE',
        targetModule: 'STORE_OPERATIONS',
        targetDepartmentId: '',
        targetUserId: '',
        letterReference: '',
        letterSummary: '',
      })
      setLetterFile(null)
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function openLetterAttachment(reqId, filename) {
    try {
      const blob = await apiRequest(`/api/system-locks/requests/${reqId}/letter`, {
        method: 'GET',
        responseType: 'blob',
      })
      const url = URL.createObjectURL(blob)
      const link = document.createElement('a')
      link.href = url
      link.download = filename || `dean-letter-${reqId}`
      document.body.appendChild(link)
      link.click()
      link.remove()
      URL.revokeObjectURL(url)
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function updateStaffCount(dept) {
    const nextCount = Number(staffDrafts[dept.id] ?? dept.staffCount)
    try {
      const updated = await apiRequest(`/api/departments/${dept.id}/staff-count`, {
        method: 'PATCH',
        body: { staffCount: nextCount },
      })
      setFeedback({ type: 'success', message: `${updated.code} ${t('staffCount')}: ${updated.staffCount}` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function submitLockRequest(e) {
    e.preventDefault()
    setFeedback(null)
    try {
      const payload = {
        requestType: lockForm.requestType,
        scopeType: lockForm.scopeType,
        targetModule: lockForm.scopeType === 'MODULE' ? lockForm.targetModule : null,
        targetDepartmentId: lockForm.scopeType === 'DEPARTMENT' && lockForm.targetDepartmentId ? Number(lockForm.targetDepartmentId) : null,
        targetUserId: lockForm.scopeType === 'USER' && lockForm.targetUserId ? Number(lockForm.targetUserId) : null,
        letterReference: lockForm.letterReference,
        letterSummary: lockForm.letterSummary,
      }
      const created = await apiRequest('/api/system-locks/requests', {
        method: 'POST',
        body: payload,
      })
      if (letterFile && created?.id) {
        const fd = new FormData()
        fd.append('file', letterFile)
        await apiRequest(`/api/system-locks/requests/${created.id}/letter`, {
          method: 'POST',
          body: fd,
        })
      }
      setFeedback({
        type: 'success',
        message: t('lockRequestSubmittedMsg', { id: created.id, ref: created.letterReference }),
      })
      setLockForm({
        requestType: 'LOCK',
        scopeType: 'MODULE',
        targetModule: 'STORE_OPERATIONS',
        targetDepartmentId: '',
        targetUserId: '',
        letterReference: '',
        letterSummary: '',
      })
      setLetterFile(null)
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function openLetterAttachment(reqId, filename) {
    try {
      const blob = await apiRequest(`/api/system-locks/requests/${reqId}/letter`, {
        method: 'GET',
        responseType: 'blob',
      })
      const url = URL.createObjectURL(blob)
      const link = document.createElement('a')
      link.href = url
      link.download = filename || `dean-letter-${reqId}`
      document.body.appendChild(link)
      link.click()
      link.remove()
      URL.revokeObjectURL(url)
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function inspectDepartmentProperty(dept) {
    try {
      const report = await apiRequest(`/api/reports/department-property?departmentId=${dept.id}`)
      setDeptProperty(report)
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  return (
    <div>
      <FeedbackBanner feedback={feedback} onDismiss={() => setFeedback(null)} />

      <div className="kpi-grid">
        <div className="kpi-card"><div className="kpi-label">{t('kpiDepts')}</div><div className="kpi-value">{departments.length}</div></div>
        <div className="kpi-card"><div className="kpi-label">{t('kpiStreams')}</div><div className="kpi-value">{streams.length}</div></div>
        <div className="kpi-card"><div className="kpi-label">{t('kpiActiveDepts')}</div><div className="kpi-value">{departments.filter((d) => d.active).length}</div></div>
        <div className="kpi-card"><div className="kpi-label">{t('kpiTotalStaff')}</div><div className="kpi-value">{totalStaff}</div></div>
      </div>

      <SectionCard
        title={t('allCollegeDepts')}
        actions={
          <div className="btn-row">
            <input
              type="search"
              placeholder={t('filterDeptsPlaceholder')}
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              style={{ padding: '6px 10px', border: '1px solid #cbd5e1', borderRadius: 7, minWidth: 240 }}
            />
            <button type="button" className="btn btn-secondary btn-sm" onClick={reload} disabled={loading}>
              {t('refresh')}
            </button>
          </div>
        }
      >
        {filteredDepartments.length === 0 ? (
          <div className="muted">{t('noDeptsFound')}</div>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{t('id')}</th>
                  <th>{t('code')}</th>
                  <th>{t('deptName')}</th>
                  {isDean && <th>{t('currentDeptHead')}</th>}
                  <th>{t('streamsInDept')}</th>
                  <th>{t('staffCount')}</th>
                  <th>{t('status')}</th>
                  <th>{t('actions')}</th>
                </tr>
              </thead>
              <tbody>
                {filteredDepartments.map((d) => {
                  const deptStreams = streamsByDept.get(d.id) || []
                  return (
                    <tr key={d.id}>
                      <td>{d.id}</td>
                      <td><strong>{d.code}</strong></td>
                      <td>
                        <div><strong>{d.name}</strong></div>
                        {d.description && <div className="muted">{d.description}</div>}
                      </td>
                      {isDean && (
                        <td>
                          {activeHeadByDept.get(d.id) ? (
                            <span>
                              <strong>{activeHeadByDept.get(d.id).fullName}</strong>{' '}
                              <span className="muted">(@{activeHeadByDept.get(d.id).username})</span>
                            </span>
                          ) : (
                            <span className="muted">{t('noHeadAssigned')}</span>
                          )}
                        </td>
                      )}
                      <td>
                        {deptStreams.length === 0 ? (
                          <span className="muted">{t('noStreams')}</span>
                        ) : (
                          deptStreams.map((s) => (
                            <div key={s.id} style={{ marginBottom: 2 }}>
                              <StatusBadge value={s.code} /> {s.name}
                            </div>
                          ))
                        )}
                      </td>
                      <td>
                        {isDean ? (
                          <div className="btn-row">
                            <input
                              type="number"
                              min="0"
                              disabled={!d.active}
                              style={{ width: 72, padding: '4px 6px', border: '1px solid #cbd5e1', borderRadius: 6 }}
                              value={staffDrafts[d.id] ?? d.staffCount}
                              onChange={(e) => setStaffDrafts({ ...staffDrafts, [d.id]: e.target.value })}
                            />
                            <button type="button" className="btn btn-secondary btn-sm" disabled={!d.active} onClick={() => updateStaffCount(d)}>
                              {t('save')}
                            </button>
                          </div>
                        ) : (
                          d.staffCount
                        )}
                      </td>
                      <td><StatusBadge value={d.active ? 'ACTIVE' : 'INACTIVE'} /></td>
                      <td>
                        {['DEAN', 'DEPARTMENT_HEAD', 'STORE_OFFICER'].includes(user.role) ? (
                          <button type="button" className="btn btn-secondary btn-sm" onClick={() => inspectDepartmentProperty(d)}>
                            {t('propertyReport')}
                          </button>
                        ) : (
                          '-'
                        )}
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        )}
      </SectionCard>

      {deptProperty && (
        <SectionCard
          title={`${t('deptPropTitle')}: ${deptProperty.departmentCode} - ${deptProperty.departmentName}`}
          actions={<button type="button" className="btn btn-secondary btn-sm" onClick={() => setDeptProperty(null)}>{t('close')}</button>}
        >
          <div className="muted" style={{ marginBottom: 10 }}>
            {t('assignedAssetsLabel')}: <strong>{deptProperty.totalAssignedAssets}</strong> · {t('damagedLabel')}: <strong>{deptProperty.damagedOrUnserviceableAssets}</strong> · {t('openConditionLabel')}: <strong>{deptProperty.openConditionReports}</strong> · {t('requisitionsSummaryLabel')}: <strong>{deptProperty.fulfilledRequisitions}/{deptProperty.totalRequisitions} {t('fulfilledSuffix')}</strong>
          </div>
          {deptProperty.assignedAssets?.length > 0 && (
            <div className="table-wrap">
              <table>
                <thead><tr><th>{t('assetTag')}</th><th>{t('itemLabel')}</th><th>{t('holderLabel')}</th><th>{t('conditionLabel')}</th><th>{t('status')}</th></tr></thead>
                <tbody>
                  {deptProperty.assignedAssets.map((a) => (
                    <tr key={a.id}>
                      <td><strong>{a.assetTag}</strong></td>
                      <td>{a.itemCode} - {a.itemName}</td>
                      <td>{a.currentHolderUsername || '-'}</td>
                      <td><StatusBadge value={a.condition} /></td>
                      <td><StatusBadge value={a.status} /></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </SectionCard>
      )}

      <SectionCard title={t('allAcademicStreams')}>
        {filteredStreams.length === 0 ? (
          <div className="muted">{t('noStreamsFound')}</div>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{t('id')}</th>
                  <th>{t('streamCode')}</th>
                  <th>{t('streamName')}</th>
                  <th>{t('departmentLabel')}</th>
                  <th>{t('description')}</th>
                  <th>{t('status')}</th>
                </tr>
              </thead>
              <tbody>
                {filteredStreams.map((s) => (
                  <tr key={s.id}>
                    <td>{s.id}</td>
                    <td><strong>{s.code}</strong></td>
                    <td>{s.name}</td>
                    <td><strong>{s.departmentCode}</strong> - {s.departmentName}</td>
                    <td className="muted">{s.description || '-'}</td>
                    <td><StatusBadge value={s.active ? 'ACTIVE' : 'INACTIVE'} /></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </SectionCard>

      {isDean && (
        <>
          <SectionCard title={t('requestHeadChangeTitle')}>
            <form onSubmit={submitHeadChangeRequest} className="form-grid">
              <div className="field">
                <label>{t('departmentLabel')}</label>
                <select
                  value={headForm.departmentId}
                  onChange={(e) => setHeadForm({ ...headForm, departmentId: e.target.value })}
                  required
                >
                  <option value="">{t('selectOption')}</option>
                  {departments.filter((d) => d.active).map((d) => {
                    const curr = activeHeadByDept.get(d.id)
                    return (
                      <option key={d.id} value={d.id}>
                        {d.code} - {d.name} ({curr ? `@${curr.username}` : t('noHeadAssigned')})
                      </option>
                    )
                  })}
                </select>
              </div>
              <div className="field">
                <label>{t('incomingHeadMode')}</label>
                <select
                  value={headForm.mode}
                  onChange={(e) => setHeadForm({ ...headForm, mode: e.target.value })}
                >
                  <option value="existing">{t('selectExistingUser')}</option>
                  <option value="new">{t('createNewHeadAccount')}</option>
                </select>
              </div>
              {headForm.mode === 'existing' ? (
                <div className="field">
                  <label>{t('proposedUserLabel')}</label>
                  <select
                    value={headForm.proposedUserId}
                    onChange={(e) => setHeadForm({ ...headForm, proposedUserId: e.target.value })}
                    required
                  >
                    <option value="">{t('selectOption')}</option>
                    {eligibleCandidates.map((u) => (
                      <option key={u.id} value={u.id}>
                        {u.fullName} (@{u.username} · {tRole(u.role)})
                      </option>
                    ))}
                  </select>
                </div>
              ) : (
                <>
                  <div className="field">
                    <label>{t('username')}</label>
                    <input
                      value={headForm.proposedUsername}
                      onChange={(e) => setHeadForm({ ...headForm, proposedUsername: e.target.value })}
                      required
                    />
                  </div>
                  <div className="field">
                    <label>{t('email')}</label>
                    <input
                      type="email"
                      value={headForm.proposedEmail}
                      onChange={(e) => setHeadForm({ ...headForm, proposedEmail: e.target.value })}
                      required
                    />
                  </div>
                  <div className="field">
                    <label>{t('fullName')}</label>
                    <input
                      value={headForm.proposedFullName}
                      onChange={(e) => setHeadForm({ ...headForm, proposedFullName: e.target.value })}
                      required
                    />
                  </div>
                  <div className="field">
                    <label>{t('fatherName')}</label>
                    <input
                      value={headForm.proposedFatherName}
                      onChange={(e) => setHeadForm({ ...headForm, proposedFatherName: e.target.value })}
                    />
                  </div>
                </>
              )}
              <div className="field">
                <label>{t('previousHeadActionLabel')}</label>
                <select
                  value={headForm.previousHeadAction}
                  onChange={(e) => setHeadForm({ ...headForm, previousHeadAction: e.target.value })}
                >
                  <option value="DEACTIVATE">{t('deactivateOldHead')}</option>
                  <option value="REASSIGN_TO_STREAM">{t('reassignOldHeadToStream')}</option>
                </select>
              </div>
              {headForm.previousHeadAction === 'REASSIGN_TO_STREAM' && (
                <div className="field">
                  <label>{t('targetStreamLabel')}</label>
                  <select
                    value={headForm.previousHeadNewStreamId}
                    onChange={(e) => setHeadForm({ ...headForm, previousHeadNewStreamId: e.target.value })}
                    required
                  >
                    <option value="">{t('selectOption')}</option>
                    {streams.filter((s) => s.active).map((s) => (
                      <option key={s.id} value={s.id}>
                        {s.departmentCode} / {s.code} - {s.name}
                      </option>
                    ))}
                  </select>
                </div>
              )}
              <div className="field" style={{ gridColumn: '1 / -1' }}>
                <label>{t('changeReasonLabel')}</label>
                <input
                  value={headForm.reason}
                  onChange={(e) => setHeadForm({ ...headForm, reason: e.target.value })}
                  required
                />
              </div>
              <div className="field" style={{ justifyContent: 'flex-end' }}>
                <button type="submit" className="btn btn-primary">{t('submitHeadChangeBtn')}</button>
              </div>
            </form>
          </SectionCard>

          <SectionCard title={t('deptHeadChangeRequests')}>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>{t('id')}</th>
                    <th>{t('departmentLabel')}</th>
                    <th>{t('currentDeptHead')}</th>
                    <th>{t('incomingHeadCol')}</th>
                    <th>{t('outgoingActionCol')}</th>
                    <th>{t('reasonCol')}</th>
                    <th>{t('status')}</th>
                    <th>{t('requestedCol')}</th>
                  </tr>
                </thead>
                <tbody>
                  {headRequests
                    .filter((r) =>
                      matchesSearch(searchQuery, r.departmentCode, r.departmentName, r.currentHeadUsername, r.proposedFullName, r.proposedUsername, r.reason, r.status)
                      && matchesStatus(statusFilter, r.status),
                    )
                    .map((r) => (
                    <tr key={r.id}>
                      <td>{r.id}</td>
                      <td><strong>{r.departmentCode}</strong> - {r.departmentName}</td>
                      <td>{r.currentHeadUsername ? `@${r.currentHeadUsername}` : t('noHeadAssigned')}</td>
                      <td><strong>{r.proposedFullName}</strong> (@{r.proposedUsername})</td>
                      <td>
                        {r.previousHeadAction === 'REASSIGN_TO_STREAM'
                          ? `${t('reassignOldHeadToStream')} (${r.previousHeadNewStreamCode || '-'})`
                          : t('deactivateOldHead')}
                      </td>
                      <td className="muted">
                        <div>{r.reason}</div>
                        {r.reviewComment && <div><em>{r.reviewComment}</em></div>}
                      </td>
                      <td><StatusBadge value={r.status} /></td>
                      <td>{formatDateTime(r.createdAt, lang)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </SectionCard>

          <SectionCard title={t('submitLockRequestTitle')}>
            <form onSubmit={submitLockRequest} className="form-grid">
              <div className="field">
                <label>{t('lockScopeLabel')}</label>
                <select value={lockForm.scopeType} onChange={(e) => setLockForm({ ...lockForm, scopeType: e.target.value })}>
                  <option value="MODULE">{t('scopeModule')}</option>
                  <option value="DEPARTMENT">{t('scopeDepartment')}</option>
                  <option value="USER">{t('scopeUser')}</option>
                  <option value="FULL_SYSTEM">{t('scopeFullSystem')}</option>
                </select>
              </div>
              {lockForm.scopeType === 'MODULE' && (
                <div className="field">
                  <label>{t('targetModuleLabel')}</label>
                  <select value={lockForm.targetModule} onChange={(e) => setLockForm({ ...lockForm, targetModule: e.target.value })}>
                    <option value="STORE_OPERATIONS">{t('modStore')}</option>
                    <option value="REQUISITIONS">{t('modRequisitions')}</option>
                    <option value="ASSETS">{t('modAssets')}</option>
                    <option value="WORKSHOP">{t('modWorkshop')}</option>
                    <option value="PLANNING_AND_REPORTS">{t('modPlanning')}</option>
                  </select>
                </div>
              )}
              {lockForm.scopeType === 'DEPARTMENT' && (
                <div className="field">
                  <label>{t('departmentLabel')}</label>
                  <select value={lockForm.targetDepartmentId} onChange={(e) => setLockForm({ ...lockForm, targetDepartmentId: e.target.value })} required>
                    <option value="">{t('selectDepartment')}</option>
                    {departments.map((d) => <option key={d.id} value={d.id}>{d.code} - {d.name}</option>)}
                  </select>
                </div>
              )}
              {lockForm.scopeType === 'USER' && (
                <div className="field">
                  <label>{t('targetUserLabel')}</label>
                  <select value={lockForm.targetUserId} onChange={(e) => setLockForm({ ...lockForm, targetUserId: e.target.value })} required>
                    <option value="">{t('selectOption')}</option>
                    {eligibleCandidates.map((u) => <option key={u.id} value={u.id}>{u.fullName} (@{u.username} · {tRole(u.role)})</option>)}
                  </select>
                </div>
              )}
              <div className="field">
                <label>{t('letterReferenceLabel')}</label>
                <input
                  placeholder="DBPTC/DEAN/2019/..."
                  value={lockForm.letterReference}
                  onChange={(e) => setLockForm({ ...lockForm, letterReference: e.target.value })}
                  required
                />
              </div>
              <div className="field">
                <label>{t('letterFileLabel')}</label>
                <input
                  type="file"
                  accept=".pdf,image/*"
                  onChange={(e) => setLetterFile(e.target.files?.[0] || null)}
                />
              </div>
              <div className="field" style={{ gridColumn: '1 / -1' }}>
                <label>{t('letterSummaryLabel')}</label>
                <input
                  value={lockForm.letterSummary}
                  onChange={(e) => setLockForm({ ...lockForm, letterSummary: e.target.value })}
                  required
                />
              </div>
              <div className="field" style={{ justifyContent: 'flex-end' }}>
                <button type="submit" className="btn btn-danger">{t('submitLockLetterBtn')}</button>
              </div>
            </form>
          </SectionCard>

          <SectionCard title={t('systemLockRequestsTitle')}>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>{t('id')}</th>
                    <th>{t('lockRequestTypeLabel')}</th>
                    <th>{t('scopeTargetCol')}</th>
                    <th>{t('letterRefCol')}</th>
                    <th>{t('reasonCol')}</th>
                    <th>{t('status')}</th>
                    <th>{t('actions')}</th>
                  </tr>
                </thead>
                <tbody>
                  {lockRequests
                    .filter((r) =>
                      matchesSearch(searchQuery, r.scopeType, r.targetModule, r.targetDepartmentCode, r.targetUsername, r.letterReference, r.letterSummary, r.status)
                      && matchesStatus(statusFilter, r.status),
                    )
                    .map((r) => (
                    <tr key={r.id}>
                      <td>{r.id}</td>
                      <td><StatusBadge value={r.requestType} /></td>
                      <td>
                        <strong>{r.scopeType}</strong>
                        <div className="muted">
                          {r.targetModule || (r.targetDepartmentCode ? `${r.targetDepartmentCode} - ${r.targetDepartmentName}` : r.targetUsername ? `@${r.targetUsername}` : t('indefiniteDuration'))}
                        </div>
                      </td>
                      <td><strong>{r.letterReference}</strong></td>
                      <td className="muted">
                        <div>{r.letterSummary}</div>
                        {r.reviewComment && <div><em>{r.reviewComment}</em></div>}
                      </td>
                      <td><StatusBadge value={r.status} /></td>
                      <td>
                        {r.hasLetterFile ? (
                          <button type="button" className="btn btn-secondary btn-sm" onClick={() => openLetterAttachment(r.id, r.letterFileName)}>
                            {t('viewLetterBtn')}
                          </button>
                        ) : '-'}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </SectionCard>

          {activeLocks.length > 0 && (
            <SectionCard title={t('activeSystemLocksTitle')}>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>{t('id')}</th>
                      <th>{t('scopeTargetCol')}</th>
                      <th>{t('letterRefCol')}</th>
                      <th>{t('reasonCol')}</th>
                      <th>{t('lockedSinceCol')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {activeLocks
                      .filter((l) =>
                        matchesSearch(searchQuery, l.scopeType, l.targetModule, l.targetDepartmentCode, l.targetUsername, l.letterReference, l.reason)
                        && matchesStatus(statusFilter, 'ACTIVE', 'LOCKED'),
                      )
                      .map((l) => (
                      <tr key={l.id}>
                        <td>{l.id}</td>
                        <td><strong>{l.scopeType}</strong> {l.targetModule || l.targetDepartmentCode || (l.targetUsername ? `@${l.targetUsername}` : '')}</td>
                        <td><strong>{l.letterReference}</strong></td>
                        <td className="muted">{l.reason}</td>
                        <td>{formatDateTime(l.lockedAt, lang)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </SectionCard>
          )}
        </>
      )}
    </div>
  )
}
