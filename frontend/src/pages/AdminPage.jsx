import { useEffect, useState } from 'react'
import { apiRequest, buildQuery } from '../api/client'
import { useConfirm } from '../components/ConfirmContext'
import { FeedbackBanner, SectionCard, StatusBadge } from '../components/UiPrimitives'
import { useI18n } from '../i18n/I18nContext'
import { formatDateTime, matchesSearch, matchesStatus, ROLES } from '../utils/formatters'

export function AdminPage({ searchQuery = '', statusFilter = 'ALL', refreshTick = 0 }) {
  const { lang, t, tRole, tWorkflowStep } = useI18n()
  const { confirmDelete } = useConfirm()
  const [tab, setTab] = useState('users')
  const [feedback, setFeedback] = useState(null)
  const [reloadTick, setReloadTick] = useState(0)

  const [users, setUsers] = useState([])
  const [departments, setDepartments] = useState([])
  const [streams, setStreams] = useState([])
  const [resets, setResets] = useState([])
  const [headRequests, setHeadRequests] = useState([])
  const [lockRequests, setLockRequests] = useState([])
  const [systemLocks, setSystemLocks] = useState([])
  const [auditLogs, setAuditLogs] = useState([])
  const [workflowSteps, setWorkflowSteps] = useState([])
  const [settings, setSettings] = useState({
    passwordExpiryDays: 90,
    maxLoginAttempts: 5,
    minRejectionWordCount: 50,
    tempPasswordValidityHours: 24,
  })

  const [userForm, setUserForm] = useState({
    username: '',
    email: '',
    password: '',
    fullName: '',
    fatherName: '',
    role: 'STORE_OFFICER',
    departmentId: '',
    streamId: '',
  })
  const [editingUser, setEditingUser] = useState(null)

  const [deptForm, setDeptForm] = useState({ code: '', name: '', description: '', staffCount: 0 })
  const [staffCounts, setStaffCounts] = useState({})
  const [streamForm, setStreamForm] = useState({ departmentId: '', code: '', name: '', description: '' })
  const [tempPasswordBanner, setTempPasswordBanner] = useState(null)

  useEffect(() => {
    let active = true
    Promise.all([
      apiRequest('/api/users?size=50'),
      apiRequest('/api/departments?size=50'),
      apiRequest('/api/streams?size=50'),
      apiRequest('/api/admin/password-resets?size=30'),
      apiRequest('/api/admin/security-settings'),
      apiRequest('/api/admin/audit-logs?size=30'),
      apiRequest('/api/admin/workflows/REQUISITION'),
      apiRequest('/api/department-head-requests?size=30'),
      apiRequest('/api/system-locks/requests?size=30'),
      apiRequest('/api/system-locks?size=30'),
    ])
      .then(([uPage, dPage, sPage, rPage, sec, logs, wf, dhPage, lkReqPage, lkPage]) => {
        if (!active) return
        setUsers(uPage?.content || [])
        setDepartments(dPage?.content || [])
        setStreams(sPage?.content || [])
        setResets(rPage?.content || [])
        setHeadRequests(dhPage?.content || [])
        setLockRequests(lkReqPage?.content || [])
        setSystemLocks(lkPage?.content || [])
        if (sec) {
          setSettings({
            passwordExpiryDays: sec.passwordExpiryDays,
            maxLoginAttempts: sec.maxLoginAttempts,
            minRejectionWordCount: sec.minRejectionWordCount,
            tempPasswordValidityHours: sec.tempPasswordValidityHours,
          })
        }
        setAuditLogs(logs?.content || [])
        setWorkflowSteps((wf?.steps || []).slice().sort((a, b) => a.stepOrder - b.stepOrder))
      })
      .catch((err) => {
        if (active) setFeedback({ type: 'error', message: err.message })
      })
    return () => {
      active = false
    }
  }, [reloadTick, refreshTick])

  function reload() {
    setReloadTick((tck) => tck + 1)
  }

  useEffect(() => {
    if (!['resets', 'headRequests', 'locks'].includes(tab)) return
    let active = true
    if (tab === 'locks') {
      Promise.all([
        apiRequest('/api/system-locks/requests?size=30'),
        apiRequest('/api/system-locks?size=30'),
      ])
        .then(([lkReqPage, lkPage]) => {
          if (!active) return
          setLockRequests(lkReqPage?.content || [])
          setSystemLocks(lkPage?.content || [])
        })
        .catch((err) => {
          if (active) setFeedback({ type: 'error', message: err.message })
        })
      return () => {
        active = false
      }
    }
    const endpoint = tab === 'resets'
      ? '/api/admin/password-resets?size=30'
      : '/api/department-head-requests?size=30'
    apiRequest(endpoint)
      .then((pageData) => {
        if (!active) return
        if (tab === 'resets') {
          setResets(pageData?.content || [])
        } else {
          setHeadRequests(pageData?.content || [])
        }
      })
      .catch((err) => {
        if (active) setFeedback({ type: 'error', message: err.message })
      })
    return () => {
      active = false
    }
  }, [tab, reloadTick, refreshTick])

  async function reviewLockRequest(id, approve) {
    let comment = 'Approved per Dean official letter'
    if (!approve) {
      const entered = window.prompt(t('rejectCommentPrompt'))
      if (entered === null) return
      if (!entered.trim()) {
        setFeedback({ type: 'error', message: t('headChangeRejectCommentRequired') })
        return
      }
      comment = entered.trim()
    }
    try {
      await apiRequest(`/api/system-locks/requests/${id}/decision`, {
        method: 'POST',
        body: { approve, comment },
      })
      setFeedback({
        type: approve ? 'success' : 'info',
        message: approve ? t('lockApprovedMsg', { id }) : t('lockRejectedMsg', { id }),
      })
      window.dispatchEvent(new CustomEvent('dbptc:system-locked'))
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function liftSystemLock(lockId) {
    const reason = window.prompt(t('unlockReasonPrompt'))
    if (reason === null) return
    if (!reason.trim()) {
      setFeedback({ type: 'error', message: t('unlockReasonRequired') })
      return
    }
    try {
      await apiRequest(`/api/system-locks/${lockId}/unlock`, {
        method: 'POST',
        body: { reason: reason.trim() },
      })
      setFeedback({ type: 'success', message: t('unlockedMsg', { id: lockId }) })
      window.dispatchEvent(new CustomEvent('dbptc:system-locked'))
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function downloadLockLetter(reqId, fileName) {
    try {
      const blob = await apiRequest(`/api/system-locks/requests/${reqId}/letter`, {
        method: 'GET',
        responseType: 'blob',
      })
      const url = URL.createObjectURL(blob)
      const link = document.createElement('a')
      link.href = url
      link.download = fileName || `dean-letter-${reqId}`
      document.body.appendChild(link)
      link.click()
      link.remove()
      URL.revokeObjectURL(url)
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function reviewHeadRequest(id, approve) {
    let comment = 'Approved and updated by System Admin'
    if (!approve) {
      const entered = window.prompt(t('rejectCommentPrompt'))
      if (entered === null) return
      if (!entered.trim()) {
        setFeedback({ type: 'error', message: t('headChangeRejectCommentRequired') })
        return
      }
      comment = entered.trim()
    }
    try {
      const res = await apiRequest(`/api/department-head-requests/${id}/decision`, {
        method: 'POST',
        body: { approve, comment },
      })
      if (approve) {
        setFeedback({
          type: 'success',
          message: t('headChangeApprovedMsg', {
            dept: res.request.departmentCode,
            user: res.request.proposedUsername,
          }),
        })
        if (res?.temporaryPassword) {
          setTempPasswordBanner(`${res.request.proposedUsername}: ${res.temporaryPassword}`)
        }
      } else {
        setFeedback({ type: 'info', message: t('headChangeRejectedMsg', { id }) })
      }
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function createUser(e) {
    e.preventDefault()
    setFeedback(null)
    try {
      const streamAllowed = ['STREAM', 'SHOP_ASSISTANT'].includes(userForm.role)
      await apiRequest('/api/users', {
        method: 'POST',
        body: {
          ...userForm,
          departmentId: userForm.departmentId ? Number(userForm.departmentId) : null,
          streamId: streamAllowed && userForm.streamId ? Number(userForm.streamId) : null,
        },
      })
      setFeedback({ type: 'success', message: `${userForm.username} — OK` })
      setUserForm({ username: '', email: '', password: '', fullName: '', fatherName: '', role: 'STORE_OFFICER', departmentId: '', streamId: '' })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function saveUserEdit(e) {
    e.preventDefault()
    if (!editingUser) return
    try {
      const streamAllowed = ['STREAM', 'SHOP_ASSISTANT'].includes(editingUser.role)
      await apiRequest(`/api/users/${editingUser.id}`, {
        method: 'PUT',
        body: {
          email: editingUser.email,
          fullName: editingUser.fullName,
          fatherName: editingUser.fatherName || null,
          role: editingUser.role,
          departmentId: editingUser.departmentId ? Number(editingUser.departmentId) : null,
          streamId: streamAllowed && editingUser.streamId ? Number(editingUser.streamId) : null,
          active: editingUser.active,
        },
      })
      setFeedback({ type: 'success', message: `${editingUser.username} — OK` })
      setEditingUser(null)
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function toggleLock(u) {
    try {
      await apiRequest(`/api/admin/users/${u.id}/${u.isLocked ? 'unlock' : 'lock'}`, { method: 'POST' })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function toggleActive(u) {
    if (u.active) {
      const ok = await confirmDelete({ targetLabel: u.username })
      if (!ok) return
    }
    try {
      await apiRequest(`/api/users/${u.id}/status`, { method: 'PATCH', body: { active: !u.active } })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function createDepartment(e) {
    e.preventDefault()
    try {
      await apiRequest('/api/departments', {
        method: 'POST',
        body: { ...deptForm, staffCount: Number(deptForm.staffCount), active: true },
      })
      setFeedback({ type: 'success', message: `${deptForm.code} — OK` })
      setDeptForm({ code: '', name: '', description: '', staffCount: 0 })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function updateStaffCount(dept) {
    const val = staffCounts[dept.id] ?? dept.staffCount
    try {
      await apiRequest(`/api/departments/${dept.id}/staff-count`, {
        method: 'PATCH',
        body: { staffCount: Number(val) },
      })
      setFeedback({ type: 'success', message: `${dept.code}: ${val}` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function createStream(e) {
    e.preventDefault()
    try {
      await apiRequest('/api/streams', {
        method: 'POST',
        body: { ...streamForm, departmentId: Number(streamForm.departmentId), active: true },
      })
      setFeedback({ type: 'success', message: `${streamForm.code} — OK` })
      setStreamForm({ departmentId: '', code: '', name: '', description: '' })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function reviewReset(id, approve) {
    try {
      const res = await apiRequest(`/api/admin/password-resets/${id}/decision`, {
        method: 'POST',
        body: { approve, comment: approve ? 'Approved' : 'Rejected' },
      })
      if (res?.temporaryPassword) {
        setTempPasswordBanner(
          `${res.request.requestedUsername}: ${res.temporaryPassword} (${formatDateTime(res.request.tempPasswordExpiresAt, lang)})`,
        )
      }
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function saveSecuritySettings(e) {
    e.preventDefault()
    try {
      await apiRequest('/api/admin/security-settings', {
        method: 'PUT',
        body: {
          passwordExpiryDays: Number(settings.passwordExpiryDays),
          maxLoginAttempts: Number(settings.maxLoginAttempts),
          minRejectionWordCount: Number(settings.minRejectionWordCount),
          tempPasswordValidityHours: Number(settings.tempPasswordValidityHours),
        },
      })
      setFeedback({ type: 'success', message: 'OK' })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  function moveWorkflowStep(index, delta) {
    const target = index + delta
    if (target < 0 || target >= workflowSteps.length) return
    const copy = workflowSteps.map((s) => ({ ...s }))
    const [moved] = copy.splice(index, 1)
    copy.splice(target, 0, moved)
    setWorkflowSteps(copy.map((s, idx) => ({ ...s, stepOrder: idx + 1 })))
  }

  function updateWorkflowField(stepKey, field, value) {
    setWorkflowSteps((prev) =>
      prev.map((s) => (s.stepKey === stepKey ? { ...s, [field]: value } : s)),
    )
  }

  async function saveWorkflow() {
    try {
      const updated = await apiRequest('/api/admin/workflows/REQUISITION', {
        method: 'PUT',
        body: {
          steps: workflowSteps.map((s, idx) => ({
            stepKey: s.stepKey,
            stepName: s.stepName,
            stepOrder: idx + 1,
            assignedRole: s.assignedRole,
            enabled: s.enabled,
            canReject: s.canReject,
            requiresComment: s.requiresComment,
            hasAvailabilityBranch: s.hasAvailabilityBranch,
            yesNextStepKey: s.yesNextStepKey || null,
            noNextStepKey: s.noNextStepKey || null,
          })),
        },
      })
      setWorkflowSteps(updated?.steps || [])
      setFeedback({ type: 'success', message: `${t('saveWorkflow')} — OK` })
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function resetWorkflowDefaults() {
    try {
      const reset = await apiRequest('/api/admin/workflows/REQUISITION/reset', { method: 'POST' })
      setWorkflowSteps(reset?.steps || [])
      setFeedback({ type: 'success', message: `${t('resetToDefault')} — OK` })
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  return (
    <div>
      <FeedbackBanner feedback={feedback} onDismiss={() => setFeedback(null)} />
      {tempPasswordBanner && (
        <div className="banner banner-info">
          <span><strong>{t('oneTimeTempPassword')}:</strong> {tempPasswordBanner}</span>
          <button type="button" className="btn btn-secondary btn-sm" onClick={() => setTempPasswordBanner(null)}>{t('close')}</button>
        </div>
      )}

      <div className="tabs">
        {['users', 'org', 'headRequests', 'locks', 'workflow', 'resets', 'security', 'audit'].map((tabKey) => (
          <button key={tabKey} type="button" className={`tab-btn ${tab === tabKey ? 'active' : ''}`} onClick={() => setTab(tabKey)}>
            {tabKey === 'users' && t('tabUsers')}
            {tabKey === 'org' && t('tabOrg')}
            {tabKey === 'headRequests' && `${t('tabHeadRequests')} (${headRequests.filter((r) => r.status === 'PENDING').length})`}
            {tabKey === 'locks' && `${t('tabSystemLocks')} (${lockRequests.filter((r) => r.status === 'PENDING').length})`}
            {tabKey === 'workflow' && t('tabWorkflow')}
            {tabKey === 'resets' && `${t('tabResets')} (${resets.filter((r) => r.status === 'PENDING').length})`}
            {tabKey === 'security' && t('tabSecurity')}
            {tabKey === 'audit' && t('tabAudit')}
          </button>
        ))}
      </div>

      {tab === 'users' && (
        <>
          <SectionCard title={t('createInstitutionalUser')}>
            <form onSubmit={createUser} className="form-grid">
              <div className="field"><label>{t('username')}</label><input value={userForm.username} onChange={(e) => setUserForm({ ...userForm, username: e.target.value })} required /></div>
              <div className="field"><label>{t('email')}</label><input type="email" value={userForm.email} onChange={(e) => setUserForm({ ...userForm, email: e.target.value })} required /></div>
              <div className="field"><label>{t('passwordMin8')}</label><input type="password" minLength={8} value={userForm.password} onChange={(e) => setUserForm({ ...userForm, password: e.target.value })} required /></div>
              <div className="field"><label>{t('fullName')}</label><input value={userForm.fullName} onChange={(e) => setUserForm({ ...userForm, fullName: e.target.value })} required /></div>
              <div className="field"><label>{t('fatherName')}</label><input value={userForm.fatherName} onChange={(e) => setUserForm({ ...userForm, fatherName: e.target.value })} /></div>
              <div className="field">
                <label>{t('role')}</label>
                <select
                  value={userForm.role}
                  onChange={(e) => {
                    const nextRole = e.target.value
                    const allowStream = ['STREAM', 'SHOP_ASSISTANT'].includes(nextRole)
                    setUserForm({
                      ...userForm,
                      role: nextRole,
                      streamId: allowStream ? userForm.streamId : '',
                    })
                  }}
                >
                  {ROLES.map((r) => <option key={r} value={r}>{tRole(r)} ({r})</option>)}
                </select>
              </div>
              <div className="field">
                <label>
                  {t('departmentLabel')} {userForm.role === 'DEPARTMENT_HEAD' ? t('requiredTag') : t('optionalTag')}
                </label>
                <select
                  value={userForm.departmentId}
                  required={userForm.role === 'DEPARTMENT_HEAD'}
                  onChange={(e) => {
                    const nextDept = e.target.value
                    const currentStream = streams.find((s) => String(s.id) === String(userForm.streamId))
                    const keepStream = !nextDept || !currentStream || String(currentStream.departmentId) === nextDept
                    setUserForm({
                      ...userForm,
                      departmentId: nextDept,
                      streamId: keepStream ? userForm.streamId : '',
                    })
                  }}
                >
                  <option value="">{t('none')}</option>
                  {departments.map((d) => <option key={d.id} value={d.id}>{d.code} - {d.name}</option>)}
                </select>
              </div>
              <div className="field">
                <label>
                  {t('streamLabel')} {['STREAM', 'SHOP_ASSISTANT'].includes(userForm.role) ? t('requiredTag') : t('notUsedForRole')}
                </label>
                <select
                  value={['STREAM', 'SHOP_ASSISTANT'].includes(userForm.role) ? userForm.streamId : ''}
                  disabled={!['STREAM', 'SHOP_ASSISTANT'].includes(userForm.role)}
                  required={['STREAM', 'SHOP_ASSISTANT'].includes(userForm.role)}
                  onChange={(e) => {
                    const nextStreamId = e.target.value
                    const chosen = streams.find((s) => String(s.id) === nextStreamId)
                    setUserForm({
                      ...userForm,
                      streamId: nextStreamId,
                      departmentId: chosen ? String(chosen.departmentId) : userForm.departmentId,
                    })
                  }}
                >
                  <option value="">{t('none')}</option>
                  {streams
                    .filter((s) => !userForm.departmentId || String(s.departmentId) === String(userForm.departmentId))
                    .map((s) => <option key={s.id} value={s.id}>{s.code} - {s.name} ({s.departmentCode})</option>)}
                </select>
              </div>
              <div className="field" style={{ justifyContent: 'flex-end' }}>
                <button type="submit" className="btn">{t('createUserBtn')}</button>
              </div>
            </form>
          </SectionCard>

          {editingUser && (
            <SectionCard
              title={`${t('editUserTitle')}: ${editingUser.username}`}
              actions={<button type="button" className="btn btn-secondary btn-sm" onClick={() => setEditingUser(null)}>{t('cancel')}</button>}
            >
              <form onSubmit={saveUserEdit} className="form-grid">
                <div className="field"><label>{t('email')}</label><input type="email" value={editingUser.email} onChange={(e) => setEditingUser({ ...editingUser, email: e.target.value })} required /></div>
                <div className="field"><label>{t('fullName')}</label><input value={editingUser.fullName} onChange={(e) => setEditingUser({ ...editingUser, fullName: e.target.value })} required /></div>
                <div className="field"><label>{t('fatherName')}</label><input value={editingUser.fatherName || ''} onChange={(e) => setEditingUser({ ...editingUser, fatherName: e.target.value })} /></div>
                <div className="field">
                  <label>{t('role')}</label>
                  <select
                    value={editingUser.role}
                    onChange={(e) => {
                      const nextRole = e.target.value
                      const allowStream = ['STREAM', 'SHOP_ASSISTANT'].includes(nextRole)
                      setEditingUser({
                        ...editingUser,
                        role: nextRole,
                        streamId: allowStream ? editingUser.streamId : '',
                      })
                    }}
                  >
                    {ROLES.map((r) => <option key={r} value={r}>{tRole(r)} ({r})</option>)}
                  </select>
                </div>
                <div className="field">
                  <label>{t('departmentLabel')} {editingUser.role === 'DEPARTMENT_HEAD' ? t('requiredTag') : t('optionalTag')}</label>
                  <select
                    value={editingUser.departmentId || ''}
                    required={editingUser.role === 'DEPARTMENT_HEAD'}
                    onChange={(e) => {
                      const nextDept = e.target.value
                      const currentStream = streams.find((s) => String(s.id) === String(editingUser.streamId))
                      const keepStream = !nextDept || !currentStream || String(currentStream.departmentId) === nextDept
                      setEditingUser({
                        ...editingUser,
                        departmentId: nextDept,
                        streamId: keepStream ? editingUser.streamId : '',
                      })
                    }}
                  >
                    <option value="">{t('none')}</option>
                    {departments.map((d) => <option key={d.id} value={d.id}>{d.code} - {d.name}</option>)}
                  </select>
                </div>
                <div className="field">
                  <label>
                    {t('streamLabel')} {['STREAM', 'SHOP_ASSISTANT'].includes(editingUser.role) ? t('requiredTag') : t('notUsedForRole')}
                  </label>
                  <select
                    value={['STREAM', 'SHOP_ASSISTANT'].includes(editingUser.role) ? (editingUser.streamId || '') : ''}
                    disabled={!['STREAM', 'SHOP_ASSISTANT'].includes(editingUser.role)}
                    required={['STREAM', 'SHOP_ASSISTANT'].includes(editingUser.role)}
                    onChange={(e) => {
                      const nextStreamId = e.target.value
                      const chosen = streams.find((s) => String(s.id) === nextStreamId)
                      setEditingUser({
                        ...editingUser,
                        streamId: nextStreamId,
                        departmentId: chosen ? String(chosen.departmentId) : editingUser.departmentId,
                      })
                    }}
                  >
                    <option value="">{t('none')}</option>
                    {streams
                      .filter((s) => !editingUser.departmentId || String(s.departmentId) === String(editingUser.departmentId))
                      .map((s) => <option key={s.id} value={s.id}>{s.code} - {s.name} ({s.departmentCode})</option>)}
                  </select>
                </div>
                <div className="field" style={{ justifyContent: 'flex-end' }}>
                  <button type="submit" className="btn">{t('saveChanges')}</button>
                </div>
              </form>
            </SectionCard>
          )}

          <SectionCard title={t('userAccounts')}>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr><th>{t('id')}</th><th>{t('username')}</th><th>{t('fullName')}</th><th>{t('role')}</th><th>{t('deptStreamCol')}</th><th>{t('status')}</th><th>{t('actions')}</th></tr>
                </thead>
                <tbody>
                  {users
                    .filter((u) => matchesSearch(searchQuery, u.username, u.email, u.fullName, u.role, u.departmentCode, u.streamCode, u.active ? 'ACTIVE' : 'INACTIVE', u.isLocked ? 'LOCKED' : '') && matchesStatus(statusFilter, u.active ? 'ACTIVE' : 'INACTIVE', u.isLocked ? 'LOCKED' : ''))
                    .map((u) => (
                    <tr key={u.id}>
                      <td>{u.id}</td>
                      <td><strong>{u.username}</strong><div className="muted">{u.email}</div></td>
                      <td>{u.fullName}</td>
                      <td><StatusBadge value={tRole(u.role)} /></td>
                      <td>{u.departmentCode || '-'} / {u.streamCode || '-'}</td>
                      <td>
                        <StatusBadge value={u.active ? 'ACTIVE' : 'INACTIVE'} />{' '}
                        {(u.isLocked || (u.role !== 'SYSTEM_ADMIN' && systemLocks.some((l) => l.isActive && (l.scopeType === 'FULL_SYSTEM' || (l.scopeType === 'DEPARTMENT' && l.targetDepartmentId === u.departmentId))))) && (
                          <StatusBadge value="LOCKED" />
                        )}
                      </td>
                      <td className="btn-row">
                        <button type="button" className="btn btn-secondary btn-sm" onClick={() => setEditingUser({ ...u })}>
                          {t('edit')}
                        </button>
                        <button type="button" className="btn btn-secondary btn-sm" onClick={() => toggleLock(u)}>
                          {u.isLocked ? t('unlock') : t('lock')}
                        </button>
                        <button type="button" className="btn btn-secondary btn-sm" onClick={() => toggleActive(u)}>
                          {u.active ? t('deactivate') : t('activate')}
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </SectionCard>
        </>
      )}

      {tab === 'org' && (
        <>
          <SectionCard title={t('createDepartment')}>
            <form onSubmit={createDepartment} className="form-grid">
              <div className="field"><label>{t('code')}</label><input value={deptForm.code} onChange={(e) => setDeptForm({ ...deptForm, code: e.target.value })} required /></div>
              <div className="field"><label>{t('name')}</label><input value={deptForm.name} onChange={(e) => setDeptForm({ ...deptForm, name: e.target.value })} required /></div>
              <div className="field"><label>{t('staffCount')}</label><input type="number" min="0" value={deptForm.staffCount} onChange={(e) => setDeptForm({ ...deptForm, staffCount: e.target.value })} /></div>
              <div className="field"><label>{t('description')}</label><input value={deptForm.description} onChange={(e) => setDeptForm({ ...deptForm, description: e.target.value })} /></div>
              <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('addDepartment')}</button></div>
            </form>
          </SectionCard>

          <SectionCard title={t('createStream')}>
            <form onSubmit={createStream} className="form-grid">
              <div className="field">
                <label>{t('departmentLabel')}</label>
                <select value={streamForm.departmentId} onChange={(e) => setStreamForm({ ...streamForm, departmentId: e.target.value })} required>
                  <option value="">{t('selectDepartment')}</option>
                  {departments.map((d) => <option key={d.id} value={d.id}>{d.code} - {d.name}</option>)}
                </select>
              </div>
              <div className="field"><label>{t('streamCode')}</label><input value={streamForm.code} onChange={(e) => setStreamForm({ ...streamForm, code: e.target.value })} required /></div>
              <div className="field"><label>{t('name')}</label><input value={streamForm.name} onChange={(e) => setStreamForm({ ...streamForm, name: e.target.value })} required /></div>
              <div className="field"><label>{t('description')}</label><input value={streamForm.description} onChange={(e) => setStreamForm({ ...streamForm, description: e.target.value })} /></div>
              <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('addStream')}</button></div>
            </form>
          </SectionCard>

          <SectionCard title={t('deptsAndStreams')}>
            <div className="table-wrap">
              <table>
                <thead><tr><th>{t('colType')}</th><th>{t('code')}</th><th>{t('name')}</th><th>{t('staffParentCol')}</th><th>{t('status')}</th></tr></thead>
                <tbody>
                  {departments
                    .filter((d) => matchesSearch(searchQuery, d.code, d.name, d.description, d.active ? 'ACTIVE' : 'INACTIVE') && matchesStatus(statusFilter, d.active ? 'ACTIVE' : 'INACTIVE'))
                    .map((d) => (
                    <tr key={`d-${d.id}`}>
                      <td>{t('departmentLabel')}</td>
                      <td><strong>{d.code}</strong></td>
                      <td>{d.name}</td>
                      <td>
                        <div className="btn-row">
                          <input
                            type="number"
                            min="0"
                            style={{ width: 80, padding: '4px 6px', border: '1px solid #cbd5e1', borderRadius: 6 }}
                            value={staffCounts[d.id] ?? d.staffCount}
                            onChange={(e) => setStaffCounts({ ...staffCounts, [d.id]: e.target.value })}
                          />
                          <button type="button" className="btn btn-secondary btn-sm" onClick={() => updateStaffCount(d)}>{t('updateStaff')}</button>
                        </div>
                      </td>
                      <td><StatusBadge value={d.active ? 'ACTIVE' : 'INACTIVE'} /></td>
                    </tr>
                  ))}
                  {streams
                    .filter((s) => matchesSearch(searchQuery, s.code, s.name, s.departmentCode, s.departmentName) && matchesStatus(statusFilter, s.active ? 'ACTIVE' : 'INACTIVE'))
                    .map((s) => (
                    <tr key={`s-${s.id}`}><td>{t('streamLabel')}</td><td><strong>{s.code}</strong></td><td>{s.name}</td><td>{s.departmentCode}</td><td><StatusBadge value={s.active ? 'ACTIVE' : 'INACTIVE'} /></td></tr>
                  ))}
                </tbody>
              </table>
            </div>
          </SectionCard>
        </>
      )}

      {tab === 'workflow' && (
        <SectionCard
          title={t('liveWorkflowPipeline')}
          actions={
            <div className="btn-row">
              <button type="button" className="btn btn-secondary btn-sm" onClick={resetWorkflowDefaults}>
                {t('resetToDefault')}
              </button>
              <button type="button" className="btn btn-sm" onClick={saveWorkflow}>
                {t('saveWorkflow')}
              </button>
            </div>
          }
        >
          <div className="banner banner-info" style={{ flexWrap: 'wrap' }}>
            <span>
              <strong>{t('activeSequence')}:</strong>{' '}
              {workflowSteps
                .filter((s) => s.enabled)
                .map((s) => {
                  const display = tWorkflowStep(s.stepKey, s.stepName)
                  return s.hasAvailabilityBranch
                    ? `${s.stepOrder}. ${display} [${tRole(s.assignedRole)}: ${lang === 'am' ? 'አዎ' : 'YES'} → ${tWorkflowStep(s.yesNextStepKey, s.yesNextStepKey || '-')} | ${lang === 'am' ? 'የለም' : 'NO'} → ${tWorkflowStep(s.noNextStepKey, s.noNextStepKey || '-')}]`
                    : `${s.stepOrder}. ${display} (${tRole(s.assignedRole)})`
                })
                .join(' → ')}
            </span>
          </div>

          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{t('colOrder')}</th>
                  <th>{t('colStepName')}</th>
                  <th>{t('colAssignedRole')}</th>
                  <th>{t('colEnabled')}</th>
                  <th>{t('colCanReject')}</th>
                  <th>{t('colCommentReq')}</th>
                  <th>{t('colAvailBranch')}</th>
                  <th>{t('colReorder')}</th>
                </tr>
              </thead>
              <tbody>
                {workflowSteps.map((s, idx) => {
                  const isCore = s.stepKey === 'STREAM_SUBMISSION' || s.stepKey === 'STORE_ISSUANCE'
                  return (
                    <tr key={s.stepKey}>
                      <td><strong>#{idx + 1}</strong><div className="muted">{tWorkflowStep(s.stepKey, s.stepKey)}</div></td>
                      <td>
                        <input
                          value={s.stepName}
                          onChange={(e) => updateWorkflowField(s.stepKey, 'stepName', e.target.value)}
                          style={{ width: '100%', minWidth: 190, padding: '5px 8px', border: '1px solid #cbd5e1', borderRadius: 6 }}
                        />
                      </td>
                      <td>
                        <select
                          value={s.assignedRole}
                          onChange={(e) => updateWorkflowField(s.stepKey, 'assignedRole', e.target.value)}
                          style={{ padding: '5px 8px', border: '1px solid #cbd5e1', borderRadius: 6 }}
                        >
                          {ROLES.filter((r) => r !== 'SYSTEM_ADMIN').map((r) => (
                            <option key={r} value={r}>{tRole(r)} ({r})</option>
                          ))}
                        </select>
                      </td>
                      <td>
                        <input
                          type="checkbox"
                          checked={s.enabled}
                          disabled={isCore}
                          onChange={(e) => updateWorkflowField(s.stepKey, 'enabled', e.target.checked)}
                        />
                      </td>
                      <td>
                        <input
                          type="checkbox"
                          checked={s.canReject}
                          onChange={(e) => updateWorkflowField(s.stepKey, 'canReject', e.target.checked)}
                        />
                      </td>
                      <td>
                        <input
                          type="checkbox"
                          checked={s.requiresComment}
                          onChange={(e) => updateWorkflowField(s.stepKey, 'requiresComment', e.target.checked)}
                        />
                      </td>
                      <td>
                        {s.hasAvailabilityBranch ? (
                          <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
                            <label className="muted">
                              {lang === 'am' ? 'አለ (YES)' : 'YES'} →{' '}
                              <select
                                value={s.yesNextStepKey || 'FINANCE_VERIFICATION'}
                                onChange={(e) => updateWorkflowField(s.stepKey, 'yesNextStepKey', e.target.value)}
                              >
                                <option value="FINANCE_VERIFICATION">{tWorkflowStep('FINANCE_VERIFICATION', 'FINANCE_VERIFICATION')}</option>
                                <option value="FINANCE_AUTHORIZATION">{tWorkflowStep('FINANCE_AUTHORIZATION', 'FINANCE_AUTHORIZATION')}</option>
                                <option value="STORE_ISSUANCE">{tWorkflowStep('STORE_ISSUANCE', 'STORE_ISSUANCE')}</option>
                              </select>
                            </label>
                            <label className="muted">
                              {lang === 'am' ? 'የለም (NO)' : 'NO'} →{' '}
                              <select
                                value={s.noNextStepKey || 'PURCHASE_REQUISITION'}
                                onChange={(e) => updateWorkflowField(s.stepKey, 'noNextStepKey', e.target.value)}
                              >
                                <option value="PURCHASE_REQUISITION">{tWorkflowStep('PURCHASE_REQUISITION', 'PURCHASE_REQUISITION')}</option>
                                <option value="FINANCE_VERIFICATION">{tWorkflowStep('FINANCE_VERIFICATION', 'FINANCE_VERIFICATION')}</option>
                              </select>
                            </label>
                          </div>
                        ) : (
                          <span className="muted">-</span>
                        )}
                      </td>
                      <td className="btn-row">
                        <button type="button" className="btn btn-secondary btn-sm" disabled={idx === 0} onClick={() => moveWorkflowStep(idx, -1)}>{t('up')}</button>
                        <button type="button" className="btn btn-secondary btn-sm" disabled={idx === workflowSteps.length - 1} onClick={() => moveWorkflowStep(idx, 1)}>{t('down')}</button>
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        </SectionCard>
      )}

      {tab === 'headRequests' && (
        <SectionCard
          title={t('deptHeadChangeRequests')}
          actions={
            <button
              type="button"
              className="btn btn-secondary btn-sm"
              onClick={async () => {
                try {
                  const dhPage = await apiRequest('/api/department-head-requests?size=30')
                  setHeadRequests(dhPage?.content || [])
                } catch (err) {
                  setFeedback({ type: 'error', message: err.message })
                }
              }}
            >
              {t('reload')}
            </button>
          }
        >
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
                  <th>{t('actions')}</th>
                </tr>
              </thead>
              <tbody>
                {headRequests
                  .filter((r) => matchesSearch(searchQuery, r.departmentCode, r.departmentName, r.currentHeadUsername, r.proposedFullName, r.proposedUsername, r.reason, r.status) && matchesStatus(statusFilter, r.status))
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
                    <td className="btn-row">
                      {r.status === 'PENDING' && (
                        <>
                          <button type="button" className="btn btn-success btn-sm" onClick={() => reviewHeadRequest(r.id, true)}>{t('approveAndUpdateHeadBtn')}</button>
                          <button type="button" className="btn btn-danger btn-sm" onClick={() => reviewHeadRequest(r.id, false)}>{t('rejectBtn')}</button>
                        </>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </SectionCard>
      )}

      {tab === 'locks' && (
        <>
          <SectionCard
            title={t('systemLockRequestsTitle')}
            actions={
              <button
                type="button"
                className="btn btn-secondary btn-sm"
                onClick={async () => {
                  try {
                    const [lkReqPage, lkPage] = await Promise.all([
                      apiRequest('/api/system-locks/requests?size=30'),
                      apiRequest('/api/system-locks?size=30'),
                    ])
                    setLockRequests(lkReqPage?.content || [])
                    setSystemLocks(lkPage?.content || [])
                  } catch (err) {
                    setFeedback({ type: 'error', message: err.message })
                  }
                }}
              >
                {t('reload')}
              </button>
            }
          >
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
                    <th>{t('requestedCol')}</th>
                    <th>{t('actions')}</th>
                  </tr>
                </thead>
                <tbody>
                  {lockRequests
                    .filter((r) => matchesSearch(searchQuery, r.scopeType, r.targetModule, r.targetDepartmentCode, r.targetUsername, r.letterReference, r.letterSummary, r.status) && matchesStatus(statusFilter, r.status))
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
                      <td>
                        <strong>{r.letterReference}</strong>
                        {r.hasLetterFile && (
                          <div>
                            <button type="button" className="btn btn-secondary btn-sm" style={{ marginTop: 4 }} onClick={() => downloadLockLetter(r.id, r.letterFileName)}>
                              {t('viewLetterBtn')}
                            </button>
                          </div>
                        )}
                      </td>
                      <td className="muted">
                        <div>{r.letterSummary}</div>
                        {r.reviewComment && <div><em>{r.reviewComment}</em></div>}
                      </td>
                      <td><StatusBadge value={r.status} /></td>
                      <td>{formatDateTime(r.createdAt, lang)}</td>
                      <td className="btn-row">
                        {r.status === 'PENDING' && (
                          <>
                            <button type="button" className="btn btn-danger btn-sm" onClick={() => reviewLockRequest(r.id, true)}>
                              {r.requestType === 'UNLOCK' ? t('approveUnlockBtn') : t('approveLockBtn')}
                            </button>
                            <button type="button" className="btn btn-secondary btn-sm" onClick={() => reviewLockRequest(r.id, false)}>
                              {t('rejectBtn')}
                            </button>
                          </>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </SectionCard>

          <SectionCard title={t('activeSystemLocksTitle')}>
            {systemLocks.filter((l) => l.isActive).length === 0 ? (
              <div className="muted">{t('noActiveLocks')}</div>
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>{t('id')}</th>
                      <th>{t('scopeTargetCol')}</th>
                      <th>{t('letterRefCol')}</th>
                      <th>{t('reasonCol')}</th>
                      <th>{t('lockedSinceCol')}</th>
                      <th>{t('actions')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {systemLocks
                      .filter((l) => l.isActive && matchesSearch(searchQuery, l.scopeType, l.targetModule, l.targetDepartmentCode, l.targetUsername, l.letterReference, l.reason) && matchesStatus(statusFilter, 'LOCKED', 'ACTIVE'))
                      .map((l) => (
                      <tr key={l.id}>
                        <td>{l.id}</td>
                        <td><strong>{l.scopeType}</strong> {l.targetModule || l.targetDepartmentCode || (l.targetUsername ? `@${l.targetUsername}` : '')}</td>
                        <td><strong>{l.letterReference}</strong></td>
                        <td className="muted">{l.reason}</td>
                        <td>{formatDateTime(l.lockedAt, lang)} ({t('indefiniteDuration')})</td>
                        <td>
                          <button type="button" className="btn btn-success btn-sm" onClick={() => liftSystemLock(l.id)}>
                            {t('unlockBtn')}
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </SectionCard>

          {systemLocks.some((l) => !l.isActive) && (
            <SectionCard title={t('lockHistoryTitle')}>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>{t('id')}</th>
                      <th>{t('scopeTargetCol')}</th>
                      <th>{t('letterRefCol')}</th>
                      <th>{t('lockedSinceCol')}</th>
                      <th>{t('unlockedByCol')}</th>
                      <th>{t('unlockReasonCol')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {systemLocks
                      .filter((l) => !l.isActive && matchesSearch(searchQuery, l.scopeType, l.targetModule, l.targetDepartmentCode, l.targetUsername, l.letterReference, l.unlockReason, l.unlockedByUsername) && matchesStatus(statusFilter, 'UNLOCKED', 'INACTIVE'))
                      .map((l) => (
                      <tr key={`h-${l.id}`}>
                        <td>{l.id}</td>
                        <td><strong>{l.scopeType}</strong> {l.targetModule || l.targetDepartmentCode || (l.targetUsername ? `@${l.targetUsername}` : '')}</td>
                        <td>{l.letterReference}</td>
                        <td>{formatDateTime(l.lockedAt, lang)}</td>
                        <td>{l.unlockedByUsername || '-'} ({l.unlockedAt ? formatDateTime(l.unlockedAt, lang) : '-'})</td>
                        <td className="muted">{l.unlockReason || '-'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </SectionCard>
          )}
        </>
      )}

      {tab === 'resets' && (
        <SectionCard
          title={t('passwordResetRequests')}
          actions={
            <button
              type="button"
              className="btn btn-secondary btn-sm"
              onClick={async () => {
                try {
                  const rPage = await apiRequest('/api/admin/password-resets?size=30')
                  setResets(rPage?.content || [])
                } catch (err) {
                  setFeedback({ type: 'error', message: err.message })
                }
              }}
            >
              {t('reload')}
            </button>
          }
        >
          <div className="table-wrap">
            <table>
              <thead><tr><th>{t('id')}</th><th>{t('username')}</th><th>{t('role')}</th><th>{t('fatherName')}</th><th>{t('status')}</th><th>{t('requestedCol')}</th><th>{t('actions')}</th></tr></thead>
              <tbody>
                {resets
                  .filter((r) => matchesSearch(searchQuery, r.requestedUsername, r.requestedRole, r.fatherName, r.status) && matchesStatus(statusFilter, r.status))
                  .map((r) => (
                  <tr key={r.id}>
                    <td>{r.id}</td>
                    <td><strong>{r.requestedUsername}</strong></td>
                    <td><StatusBadge value={tRole(r.requestedRole)} /></td>
                    <td>{r.fatherName}</td>
                    <td><StatusBadge value={r.status} /></td>
                    <td>{formatDateTime(r.createdAt, lang)}</td>
                    <td className="btn-row">
                      {r.status === 'PENDING' && (
                        <>
                          <button type="button" className="btn btn-success btn-sm" onClick={() => reviewReset(r.id, true)}>{t('approveTempBtn')}</button>
                          <button type="button" className="btn btn-danger btn-sm" onClick={() => reviewReset(r.id, false)}>{t('rejectBtn')}</button>
                        </>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </SectionCard>
      )}

      {tab === 'security' && (
        <SectionCard title={t('securityPolicyConfig')}>
          <form onSubmit={saveSecuritySettings} className="form-grid">
            <div className="field"><label>{t('passwordExpiryDays')}</label><input type="number" min="1" max="3650" value={settings.passwordExpiryDays} onChange={(e) => setSettings({ ...settings, passwordExpiryDays: e.target.value })} /></div>
            <div className="field"><label>{t('maxLoginAttempts')}</label><input type="number" min="1" max="50" value={settings.maxLoginAttempts} onChange={(e) => setSettings({ ...settings, maxLoginAttempts: e.target.value })} /></div>
            <div className="field"><label>{t('minRejectionWords')}</label><input type="number" min="1" max="1000" value={settings.minRejectionWordCount} onChange={(e) => setSettings({ ...settings, minRejectionWordCount: e.target.value })} /></div>
            <div className="field"><label>{t('tempPasswordHours')}</label><input type="number" min="1" max="720" value={settings.tempPasswordValidityHours} onChange={(e) => setSettings({ ...settings, tempPasswordValidityHours: e.target.value })} /></div>
            <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('savePolicy')}</button></div>
          </form>
        </SectionCard>
      )}

      {tab === 'audit' && (
        <SectionCard
          title={t('systemAuditLogs')}
          actions={
            <button
              type="button"
              className="btn btn-secondary btn-sm"
              onClick={async () => {
                const logs = await apiRequest(`/api/admin/audit-logs${buildQuery({ size: 50 })}`)
                setAuditLogs(logs?.content || [])
              }}
            >
              {t('reload')}
            </button>
          }
        >
          <div className="table-wrap">
            <table>
              <thead><tr><th>{t('colTime')}</th><th>{t('colActor')}</th><th>{t('colAction')}</th><th>{t('colEntity')}</th><th>{t('colDetails')}</th></tr></thead>
              <tbody>
                {auditLogs
                  .filter((a) => matchesSearch(searchQuery, a.actorUsername, a.actorRole, a.action, a.entityType, a.entityId, a.detailsJson) && matchesStatus(statusFilter, a.action))
                  .map((a) => (
                  <tr key={a.id}>
                    <td>{formatDateTime(a.createdAt, lang)}</td>
                    <td>{a.actorUsername || '-'} ({a.actorRole ? tRole(a.actorRole) : '-'})</td>
                    <td><strong>{a.action}</strong></td>
                    <td>{a.entityType} #{a.entityId ?? '-'}</td>
                    <td className="muted">{a.detailsJson || '-'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </SectionCard>
      )}
    </div>
  )
}
