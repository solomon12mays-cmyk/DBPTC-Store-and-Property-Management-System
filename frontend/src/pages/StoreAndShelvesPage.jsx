import { useEffect, useMemo, useState } from 'react'
import { apiRequest } from '../api/client'
import { useConfirm } from '../components/ConfirmContext'
import { FeedbackBanner, SectionCard, StatusBadge } from '../components/UiPrimitives'
import { useI18n } from '../i18n/I18nContext'
import { matchesSearch, matchesStatus } from '../utils/formatters'

function emptyRecvLine() {
  return { itemId: '', shelfId: '', quantityReceived: 10, unitCost: 100, batchNumber: '', expiryDate: '', remarks: '' }
}

export function StoreAndShelvesPage({ user, searchQuery = '', statusFilter = 'ALL', refreshTick = 0, forcedTab = null, onSelectNavTab = null }) {
  const { t, tStatus } = useI18n()
  const { confirmDelete } = useConfirm()
  const [tab, setTab] = useState(user.role === 'STORE_OFFICER' || user.role === 'DEAN' ? 'shelves' : 'catalog')
  const [feedback, setFeedback] = useState(null)
  const [reloadTick, setReloadTick] = useState(0)

  const [shelves, setShelves] = useState([])
  const [categories, setCategories] = useState([])
  const [items, setItems] = useState([])
  const [inventory, setInventory] = useState([])
  const [receiving, setReceiving] = useState([])
  const [issuing, setIssuing] = useState([])
  const [binCards, setBinCards] = useState([])
  const [stockCards, setStockCards] = useState([])
  const [purchases, setPurchases] = useState([])
  const [requisitions, setRequisitions] = useState([])
  const [selectedVoucher, setSelectedVoucher] = useState(null)

  const [shelfForm, setShelfForm] = useState({ shelfCode: '', name: '', location: '', description: '', capacity: 200 })
  const [catForm, setCatForm] = useState({ code: '', name: '', itemType: 'CONSUMABLE', description: '' })
  const [itemForm, setItemForm] = useState({
    categoryId: '', itemCode: '', name: '', description: '', unitOfMeasure: 'Ream',
    itemType: 'CONSUMABLE', reorderLevel: 10, standardUnitCost: 100,
  })
  const [editingItem, setEditingItem] = useState(null)

  const [recvForm, setRecvForm] = useState({
    voucherNumber: '',
    purchaseRequisitionId: '',
    supplierName: '',
    invoiceNumber: '',
    deliveryNoteNumber: '',
    receivedDate: '',
    remarks: '',
    lines: [emptyRecvLine()],
  })

  const [issueForm, setIssueForm] = useState({
    voucherNumber: '',
    requisitionId: '',
    requisitionItemId: '',
    shelfId: '',
    quantityIssued: 1,
    issueDate: '',
    remarks: '',
  })

  const [reviewComments, setReviewComments] = useState({})

  const isStore = user.role === 'STORE_OFFICER'
  const isDean = user.role === 'DEAN'
  const canViewVouchers = isStore || isDean || user.role === 'FINANCE_OFFICER'
  const effectiveTab = forcedTab || tab

  useEffect(() => {
    let active = true
    Promise.all([
      isStore || isDean ? apiRequest('/api/shelves?size=50') : Promise.resolve(null),
      apiRequest('/api/items/categories?size=50'),
      apiRequest('/api/items?size=50'),
      apiRequest('/api/inventory?size=50'),
      canViewVouchers ? apiRequest('/api/receiving?size=30') : Promise.resolve(null),
      canViewVouchers ? apiRequest('/api/issuing?size=30') : Promise.resolve(null),
      canViewVouchers ? apiRequest('/api/inventory/bin-cards?size=25') : Promise.resolve(null),
      canViewVouchers ? apiRequest('/api/inventory/stock-record-cards?size=25') : Promise.resolve(null),
      isStore ? apiRequest('/api/purchases?size=30') : Promise.resolve(null),
      isStore ? apiRequest('/api/requisitions?size=50') : Promise.resolve(null),
    ])
      .then(([sh, ca, it, inv, rcv, iss, bc, sc, pr, req]) => {
        if (!active) return
        setShelves(sh?.content || [])
        setCategories(ca?.content || [])
        setItems(it?.content || [])
        setInventory(inv?.content || [])
        setReceiving(rcv?.content || [])
        setIssuing(iss?.content || [])
        setBinCards(bc?.content || [])
        setStockCards(sc?.content || [])
        setPurchases(pr?.content || [])
        setRequisitions(req?.content || [])
      })
      .catch((err) => {
        if (active) setFeedback({ type: 'error', message: err.message })
      })
    return () => {
      active = false
    }
  }, [canViewVouchers, isDean, isStore, reloadTick, refreshTick])

  function reload() {
    setReloadTick((tck) => tck + 1)
  }

  function switchTab(nextTab) {
    setTab(nextTab)
    if (onSelectNavTab) {
      if (nextTab === 'model19' || nextTab === 'model22') {
        onSelectNavTab(nextTab)
      } else {
        onSelectNavTab('store')
      }
    }
  }

  const activeShelves = useMemo(
    () => shelves.filter((s) => s.status === 'ACTIVE'),
    [shelves],
  )

  const issuableRequisitions = useMemo(
    () => requisitions.filter((r) => ['ISSUANCE_AUTHORIZED', 'PARTIALLY_ISSUED'].includes(r.status)),
    [requisitions],
  )

  const selectedRequisition = useMemo(
    () => issuableRequisitions.find((r) => String(r.id) === String(issueForm.requisitionId)) || null,
    [issuableRequisitions, issueForm.requisitionId],
  )

  const selectableReqItems = useMemo(
    () => (selectedRequisition?.items || []).filter((it) => Number(it.outstandingQuantity) > 0),
    [selectedRequisition],
  )

  const selectedReqItem = useMemo(
    () => selectableReqItems.find((it) => String(it.id) === String(issueForm.requisitionItemId)) || null,
    [selectableReqItems, issueForm.requisitionItemId],
  )

  const stockByShelfForSelectedItem = useMemo(() => {
    const map = new Map()
    if (!selectedReqItem) return map
    for (const inv of inventory) {
      if (inv.itemId === selectedReqItem.itemId) {
        map.set(inv.shelfId, inv.availableQuantity)
      }
    }
    return map
  }, [inventory, selectedReqItem])

  async function createShelf(e) {
    e.preventDefault()
    try {
      await apiRequest('/api/shelves', { method: 'POST', body: { ...shelfForm, capacity: Number(shelfForm.capacity) } })
      setFeedback({ type: 'success', message: `${shelfForm.shelfCode} — OK` })
      setShelfForm({ shelfCode: '', name: '', location: '', description: '', capacity: 200 })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function shelfAction(id, action, body, targetLabel = '') {
    if (action === 'deactivate') {
      const ok = await confirmDelete({ targetLabel: targetLabel || `#${id}` })
      if (!ok) return
    }
    try {
      await apiRequest(`/api/shelves/${id}/${action}`, { method: 'POST', body })
      setFeedback({ type: 'success', message: `#${id} — OK` })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function removeRecvLine(idx) {
    const ok = await confirmDelete({ targetLabel: `${t('modelCol')} #${idx + 1}` })
    if (!ok) return
    setRecvForm((prev) => ({ ...prev, lines: prev.lines.filter((_, i) => i !== idx) }))
  }

  async function createCategory(e) {
    e.preventDefault()
    try {
      await apiRequest('/api/items/categories', { method: 'POST', body: catForm })
      setFeedback({ type: 'success', message: `${catForm.code} — OK` })
      setCatForm({ code: '', name: '', itemType: 'CONSUMABLE', description: '' })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function createItem(e) {
    e.preventDefault()
    try {
      await apiRequest('/api/items', {
        method: 'POST',
        body: {
          ...itemForm,
          categoryId: Number(itemForm.categoryId),
          reorderLevel: Number(itemForm.reorderLevel),
          standardUnitCost: Number(itemForm.standardUnitCost),
          active: true,
        },
      })
      setFeedback({ type: 'success', message: `${itemForm.itemCode} — OK` })
      setItemForm({ ...itemForm, itemCode: '', name: '', description: '' })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  async function saveItemEdit(e) {
    e.preventDefault()
    if (!editingItem) return
    try {
      await apiRequest(`/api/items/${editingItem.id}`, {
        method: 'PUT',
        body: {
          categoryId: Number(editingItem.categoryId),
          itemCode: editingItem.itemCode,
          name: editingItem.name,
          description: editingItem.description || null,
          unitOfMeasure: editingItem.unitOfMeasure,
          itemType: editingItem.itemType,
          reorderLevel: Number(editingItem.reorderLevel),
          standardUnitCost: editingItem.standardUnitCost !== '' && editingItem.standardUnitCost !== null ? Number(editingItem.standardUnitCost) : null,
          depreciationRate: editingItem.depreciationRate ?? null,
          usefulLifeYears: editingItem.usefulLifeYears ?? null,
          active: editingItem.active,
        },
      })
      setFeedback({ type: 'success', message: `${editingItem.itemCode} — OK` })
      setEditingItem(null)
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  function updateRecvLine(index, field, value) {
    setRecvForm((prev) => ({
      ...prev,
      lines: prev.lines.map((line, i) => (i === index ? { ...line, [field]: value } : line)),
    }))
  }

  async function postModel19(e) {
    e.preventDefault()
    try {
      const created = await apiRequest('/api/receiving', {
        method: 'POST',
        body: {
          voucherNumber: recvForm.voucherNumber.trim() || null,
          purchaseRequisitionId: recvForm.purchaseRequisitionId ? Number(recvForm.purchaseRequisitionId) : null,
          supplierName: recvForm.supplierName,
          invoiceNumber: recvForm.invoiceNumber || null,
          deliveryNoteNumber: recvForm.deliveryNoteNumber || null,
          receivedDate: recvForm.receivedDate || null,
          remarks: recvForm.remarks || null,
          items: recvForm.lines.map((line) => ({
            itemId: Number(line.itemId),
            shelfId: Number(line.shelfId),
            quantityReceived: Number(line.quantityReceived),
            unitCost: Number(line.unitCost),
            batchNumber: line.batchNumber || null,
            expiryDate: line.expiryDate || null,
            remarks: line.remarks || null,
          })),
        },
      })
      setFeedback({ type: 'success', message: `${created.voucherNumber} — OK` })
      setRecvForm({
        voucherNumber: '',
        purchaseRequisitionId: '',
        supplierName: '',
        invoiceNumber: '',
        deliveryNoteNumber: '',
        receivedDate: '',
        remarks: '',
        lines: [emptyRecvLine()],
      })
      setSelectedVoucher({ kind: 'MODEL19', data: created })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  function handleSelectIssueReq(nextReqId) {
    const req = issuableRequisitions.find((r) => String(r.id) === String(nextReqId))
    const firstItem = req?.items?.find((it) => Number(it.outstandingQuantity) > 0) || null
    setIssueForm((prev) => ({
      ...prev,
      requisitionId: nextReqId,
      requisitionItemId: firstItem ? String(firstItem.id) : '',
      quantityIssued: firstItem ? firstItem.outstandingQuantity : 1,
    }))
  }

  function handleSelectIssueItem(nextItemId) {
    const it = selectableReqItems.find((row) => String(row.id) === String(nextItemId))
    setIssueForm((prev) => ({
      ...prev,
      requisitionItemId: nextItemId,
      quantityIssued: it ? it.outstandingQuantity : prev.quantityIssued,
    }))
  }

  async function postModel22(e) {
    e.preventDefault()
    try {
      const created = await apiRequest('/api/issuing', {
        method: 'POST',
        body: {
          voucherNumber: issueForm.voucherNumber.trim() || null,
          requisitionId: Number(issueForm.requisitionId),
          issueDate: issueForm.issueDate || null,
          remarks: issueForm.remarks || null,
          items: [{
            requisitionItemId: Number(issueForm.requisitionItemId),
            shelfId: Number(issueForm.shelfId),
            quantityIssued: Number(issueForm.quantityIssued),
            remarks: issueForm.remarks || null,
          }],
        },
      })
      setFeedback({ type: 'success', message: `${created.voucherNumber} — OK` })
      setIssueForm({
        voucherNumber: '',
        requisitionId: '',
        requisitionItemId: '',
        shelfId: '',
        quantityIssued: 1,
        issueDate: '',
        remarks: '',
      })
      setSelectedVoucher({ kind: 'MODEL22', data: created })
      reload()
    } catch (err) {
      setFeedback({ type: 'error', message: err.message })
    }
  }

  return (
    <div>
      <FeedbackBanner feedback={feedback} onDismiss={() => setFeedback(null)} />

      <div className="tabs">
        {(isStore || isDean) && (
          <button type="button" className={`tab-btn ${effectiveTab === 'shelves' ? 'active' : ''}`} onClick={() => switchTab('shelves')}>
            {t('tabShelves')}
          </button>
        )}
        <button type="button" className={`tab-btn ${effectiveTab === 'catalog' ? 'active' : ''}`} onClick={() => switchTab('catalog')}>
          {t('tabCatalog')}
        </button>
        <button type="button" className={`tab-btn ${effectiveTab === 'inventory' ? 'active' : ''}`} onClick={() => switchTab('inventory')}>
          {t('tabInventory')}
        </button>
        {canViewVouchers && (
          <>
            <button type="button" className={`tab-btn ${effectiveTab === 'model19' ? 'active' : ''}`} onClick={() => switchTab('model19')}>
              {t('tabModel19')}
            </button>
            <button type="button" className={`tab-btn ${effectiveTab === 'model22' ? 'active' : ''}`} onClick={() => switchTab('model22')}>
              {t('tabModel22')}
            </button>
          </>
        )}
      </div>

      {effectiveTab === 'shelves' && (isStore || isDean) && (
        <>
          {isStore && (
            <SectionCard title={t('createShelfTitle')}>
              <form onSubmit={createShelf} className="form-grid">
                <div className="field"><label>{t('shelfCode')}</label><input value={shelfForm.shelfCode} onChange={(e) => setShelfForm({ ...shelfForm, shelfCode: e.target.value })} required /></div>
                <div className="field"><label>{t('name')}</label><input value={shelfForm.name} onChange={(e) => setShelfForm({ ...shelfForm, name: e.target.value })} required /></div>
                <div className="field"><label>{t('location')}</label><input value={shelfForm.location} onChange={(e) => setShelfForm({ ...shelfForm, location: e.target.value })} required /></div>
                <div className="field"><label>{t('capacity')}</label><input type="number" min="1" value={shelfForm.capacity} onChange={(e) => setShelfForm({ ...shelfForm, capacity: e.target.value })} /></div>
                <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('createShelfBtn')}</button></div>
              </form>
            </SectionCard>
          )}

          <SectionCard title={t('storeShelves')}>
            <div className="table-wrap">
              <table>
                <thead><tr><th>{t('code')}</th><th>{t('nameAndLocation')}</th><th>{t('status')}</th><th>{t('reviewComment')}</th><th>{t('workflowActions')}</th></tr></thead>
                <tbody>
                  {shelves
                    .filter((s) => matchesSearch(searchQuery, s.shelfCode, s.name, s.location, s.status, s.reviewComment) && matchesStatus(statusFilter, s.status))
                    .map((s) => (
                    <tr key={s.id}>
                      <td><strong>{s.shelfCode}</strong></td>
                      <td>{s.name}<div className="muted">{s.location}</div></td>
                      <td><StatusBadge value={s.status} /></td>
                      <td>{s.reviewComment || '-'}</td>
                      <td>
                        <div className="btn-row">
                          {isStore && (s.status === 'DRAFT' || s.status === 'RETURNED_FOR_CORRECTION') && (
                            <button type="button" className="btn btn-sm" onClick={() => shelfAction(s.id, 'submit')}>{t('submit')}</button>
                          )}
                          {isStore && s.status === 'APPROVED' && (
                            <button type="button" className="btn btn-success btn-sm" onClick={() => shelfAction(s.id, 'activate')}>{t('activate')}</button>
                          )}
                          {isStore && s.status === 'ACTIVE' && (
                            <button type="button" className="btn btn-secondary btn-sm" onClick={() => shelfAction(s.id, 'deactivate', undefined, s.shelfCode)}>{t('deactivate')}</button>
                          )}
                          {isDean && s.status === 'PENDING_APPROVAL' && (
                            <>
                              <input
                                style={{ padding: '4px 8px', border: '1px solid #cbd5e1', borderRadius: 6 }}
                                placeholder={t('commentPlaceholder')}
                                value={reviewComments[s.id] || ''}
                                onChange={(e) => setReviewComments({ ...reviewComments, [s.id]: e.target.value })}
                              />
                              <button type="button" className="btn btn-success btn-sm" onClick={() => shelfAction(s.id, 'review', { decision: 'APPROVE', comment: reviewComments[s.id] || 'Approved' })}>{t('approve')}</button>
                              <button type="button" className="btn btn-secondary btn-sm" onClick={() => shelfAction(s.id, 'review', { decision: 'RETURN_FOR_CORRECTION', comment: reviewComments[s.id] || 'Return for correction' })}>{t('returnBtn')}</button>
                              <button type="button" className="btn btn-danger btn-sm" onClick={() => shelfAction(s.id, 'review', { decision: 'REJECT', comment: reviewComments[s.id] || '' })}>{t('rejectBtn')}</button>
                            </>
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

      {effectiveTab === 'catalog' && (
        <>
          {isStore && (
            <>
              <SectionCard title={t('addCategory')}>
                <form onSubmit={createCategory} className="form-grid">
                  <div className="field"><label>{t('code')}</label><input value={catForm.code} onChange={(e) => setCatForm({ ...catForm, code: e.target.value })} required /></div>
                  <div className="field"><label>{t('name')}</label><input value={catForm.name} onChange={(e) => setCatForm({ ...catForm, name: e.target.value })} required /></div>
                  <div className="field">
                    <label>{t('itemType')}</label>
                    <select value={catForm.itemType} onChange={(e) => setCatForm({ ...catForm, itemType: e.target.value })}>
                      <option value="CONSUMABLE">{tStatus('CONSUMABLE')}</option>
                      <option value="FIXED_ASSET">{tStatus('FIXED_ASSET')}</option>
                    </select>
                  </div>
                  <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('createCategoryBtn')}</button></div>
                </form>
              </SectionCard>

              <SectionCard title={t('addCatalogItem')}>
                <form onSubmit={createItem} className="form-grid">
                  <div className="field">
                    <label>{t('category')}</label>
                    <select value={itemForm.categoryId} onChange={(e) => setItemForm({ ...itemForm, categoryId: e.target.value })} required>
                      <option value="">{t('selectItem')}</option>
                      {categories.map((c) => <option key={c.id} value={c.id}>{c.code} - {c.name}</option>)}
                    </select>
                  </div>
                  <div className="field"><label>{t('itemCode')}</label><input value={itemForm.itemCode} onChange={(e) => setItemForm({ ...itemForm, itemCode: e.target.value })} required /></div>
                  <div className="field"><label>{t('name')}</label><input value={itemForm.name} onChange={(e) => setItemForm({ ...itemForm, name: e.target.value })} required /></div>
                  <div className="field"><label>{t('unitOfMeasure')}</label><input value={itemForm.unitOfMeasure} onChange={(e) => setItemForm({ ...itemForm, unitOfMeasure: e.target.value })} required /></div>
                  <div className="field">
                    <label>{t('itemType')}</label>
                    <select value={itemForm.itemType} onChange={(e) => setItemForm({ ...itemForm, itemType: e.target.value })}>
                      <option value="CONSUMABLE">{tStatus('CONSUMABLE')}</option>
                      <option value="FIXED_ASSET">{tStatus('FIXED_ASSET')}</option>
                    </select>
                  </div>
                  <div className="field"><label>{t('reorderLevel')}</label><input type="number" min="0" value={itemForm.reorderLevel} onChange={(e) => setItemForm({ ...itemForm, reorderLevel: e.target.value })} /></div>
                  <div className="field"><label>{t('standardCost')}</label><input type="number" min="0" step="0.01" value={itemForm.standardUnitCost} onChange={(e) => setItemForm({ ...itemForm, standardUnitCost: e.target.value })} /></div>
                  <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('createItemBtn')}</button></div>
                </form>
              </SectionCard>

              {editingItem && (
                <SectionCard
                  title={`${t('editItemTitle')}: ${editingItem.itemCode}`}
                  actions={<button type="button" className="btn btn-secondary btn-sm" onClick={() => setEditingItem(null)}>{t('cancel')}</button>}
                >
                  <form onSubmit={saveItemEdit} className="form-grid">
                    <div className="field"><label>{t('itemCode')}</label><input value={editingItem.itemCode} onChange={(e) => setEditingItem({ ...editingItem, itemCode: e.target.value })} required /></div>
                    <div className="field"><label>{t('name')}</label><input value={editingItem.name} onChange={(e) => setEditingItem({ ...editingItem, name: e.target.value })} required /></div>
                    <div className="field"><label>{t('unitOfMeasure')}</label><input value={editingItem.unitOfMeasure} onChange={(e) => setEditingItem({ ...editingItem, unitOfMeasure: e.target.value })} required /></div>
                    <div className="field"><label>{t('reorderLevel')}</label><input type="number" min="0" value={editingItem.reorderLevel} onChange={(e) => setEditingItem({ ...editingItem, reorderLevel: e.target.value })} /></div>
                    <div className="field"><label>{t('standardCost')}</label><input type="number" min="0" step="0.01" value={editingItem.standardUnitCost ?? ''} onChange={(e) => setEditingItem({ ...editingItem, standardUnitCost: e.target.value })} /></div>
                    <div className="field">
                      <label>{t('status')}</label>
                      <select value={String(editingItem.active)} onChange={(e) => setEditingItem({ ...editingItem, active: e.target.value === 'true' })}>
                        <option value="true">{tStatus('ACTIVE')}</option>
                        <option value="false">{tStatus('INACTIVE')}</option>
                      </select>
                    </div>
                    <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn">{t('saveItemBtn')}</button></div>
                  </form>
                </SectionCard>
              )}
            </>
          )}

          <SectionCard title={t('itemCatalog')}>
            <div className="table-wrap">
              <table>
                <thead><tr><th>{t('id')}</th><th>{t('code')}</th><th>{t('name')}</th><th>{t('category')}</th><th>{t('colType')}</th><th>{t('unitOfMeasure')}</th><th>{t('reorderLevel')}</th>{isStore && <th />}</tr></thead>
                <tbody>
                  {items
                    .filter((i) => matchesSearch(searchQuery, i.itemCode, i.name, i.categoryName, i.itemType, i.unitOfMeasure) && matchesStatus(statusFilter, i.active ? 'ACTIVE' : 'INACTIVE', i.itemType))
                    .map((i) => (
                    <tr key={i.id}>
                      <td>{i.id}</td><td><strong>{i.itemCode}</strong></td><td>{i.name}</td><td>{i.categoryName}</td>
                      <td><StatusBadge value={i.itemType} /></td><td>{i.unitOfMeasure}</td><td>{i.reorderLevel}</td>
                      {isStore && (
                        <td>
                          <button type="button" className="btn btn-secondary btn-sm" onClick={() => setEditingItem({ ...i })}>{t('edit')}</button>
                        </td>
                      )}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </SectionCard>
        </>
      )}

      {effectiveTab === 'inventory' && (
        <>
          <SectionCard title={t('currentStockBalances')}>
            <div className="table-wrap">
              <table>
                <thead><tr><th>{t('itemLabel')}</th><th>{t('shelf')}</th><th>{t('onHand')}</th><th>{t('reserved')}</th><th>{t('available')}</th><th>{t('status')}</th></tr></thead>
                <tbody>
                  {inventory
                    .filter((s) => matchesSearch(searchQuery, s.itemCode, s.itemName, s.shelfCode, s.shelfName, s.lowStock ? 'LOW_STOCK' : 'AVAILABLE') && matchesStatus(statusFilter, s.lowStock ? 'LOW_STOCK' : 'AVAILABLE'))
                    .map((s) => (
                    <tr key={s.id}>
                      <td><strong>{s.itemCode}</strong> - {s.itemName}</td>
                      <td>{s.shelfCode} ({s.shelfName})</td>
                      <td>{s.quantityOnHand} {s.unitOfMeasure}</td>
                      <td>{s.reservedQuantity}</td>
                      <td><strong>{s.availableQuantity}</strong></td>
                      <td><StatusBadge value={s.lowStock ? 'LOW_STOCK' : 'AVAILABLE'} /></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </SectionCard>

          <SectionCard title={t('recentCards')}>
            <div className="table-wrap">
              <table>
                <thead><tr><th>{t('cardCol')}</th><th>{t('date')}</th><th>{t('voucherCol')}</th><th>{t('itemShelfCol')}</th><th>{t('inCol')}</th><th>{t('outCol')}</th><th>{t('balanceCol')}</th></tr></thead>
                <tbody>
                  {binCards
                    .filter((b) => matchesSearch(searchQuery, 'Bin Card', b.voucherNumber, b.itemCode, b.shelfCode, b.transactionDate) && matchesStatus(statusFilter, 'POSTED'))
                    .map((b) => (
                    <tr key={`b-${b.id}`}>
                      <td>Bin Card</td><td>{b.transactionDate}</td><td>{b.voucherNumber}</td>
                      <td>{b.itemCode} @ {b.shelfCode}</td><td>{b.quantityIn}</td><td>{b.quantityOut}</td><td>{b.balanceAfter}</td>
                    </tr>
                  ))}
                  {stockCards
                    .filter((s) => matchesSearch(searchQuery, 'Stock Card', s.voucherNumber, s.itemCode, s.transactionDate) && matchesStatus(statusFilter, 'POSTED'))
                    .map((s) => (
                    <tr key={`s-${s.id}`}>
                      <td>Stock Card</td><td>{s.transactionDate}</td><td>{s.voucherNumber}</td>
                      <td>{s.itemCode}</td><td>{s.quantityIn}</td><td>{s.quantityOut}</td><td>{s.balanceQuantity} ({s.balanceValue})</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </SectionCard>
        </>
      )}

      {effectiveTab === 'model19' && canViewVouchers && (
        <>
          {isStore && (
            <SectionCard title={t('model19Title')}>
              <form onSubmit={postModel19} style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
                <div className="form-grid">
                  <div className="field">
                    <label>{t('voucherNumberOpt')}</label>
                    <input value={recvForm.voucherNumber} onChange={(e) => setRecvForm({ ...recvForm, voucherNumber: e.target.value })} placeholder="M19-..." />
                  </div>
                  <div className="field">
                    <label>{t('purchaseReqOpt')}</label>
                    <select value={recvForm.purchaseRequisitionId} onChange={(e) => setRecvForm({ ...recvForm, purchaseRequisitionId: e.target.value })}>
                      <option value="">{t('none')}</option>
                      {purchases.map((p) => (
                        <option key={p.id} value={p.id}>{p.purchaseNumber} ({tStatus(p.status)})</option>
                      ))}
                    </select>
                  </div>
                  <div className="field"><label>{t('supplier')}</label><input value={recvForm.supplierName} onChange={(e) => setRecvForm({ ...recvForm, supplierName: e.target.value })} required /></div>
                  <div className="field"><label>{t('invoiceNo')}</label><input value={recvForm.invoiceNumber} onChange={(e) => setRecvForm({ ...recvForm, invoiceNumber: e.target.value })} /></div>
                  <div className="field"><label>{t('deliveryNoteNo')}</label><input value={recvForm.deliveryNoteNumber} onChange={(e) => setRecvForm({ ...recvForm, deliveryNoteNumber: e.target.value })} /></div>
                  <div className="field"><label>{t('receivedDate')}</label><input type="date" value={recvForm.receivedDate} onChange={(e) => setRecvForm({ ...recvForm, receivedDate: e.target.value })} /></div>
                  <div className="field"><label>{t('remarks')}</label><input value={recvForm.remarks} onChange={(e) => setRecvForm({ ...recvForm, remarks: e.target.value })} /></div>
                </div>

                {recvForm.lines.map((line, idx) => (
                  <div key={idx} className="form-grid" style={{ padding: 12, border: '1px solid var(--border)', borderRadius: 8 }}>
                    <div className="field">
                      <label>{t('itemLabel')}</label>
                      <select value={line.itemId} onChange={(e) => updateRecvLine(idx, 'itemId', e.target.value)} required>
                        <option value="">{t('selectItem')}</option>
                        {items.map((i) => <option key={i.id} value={i.id}>{i.itemCode} - {i.name} ({i.unitOfMeasure})</option>)}
                      </select>
                    </div>
                    <div className="field">
                      <label>{t('activeShelf')}</label>
                      <select value={line.shelfId} onChange={(e) => updateRecvLine(idx, 'shelfId', e.target.value)} required>
                        <option value="">{t('selectActiveShelf')}</option>
                        {activeShelves.map((s) => <option key={s.id} value={s.id}>{s.shelfCode} - {s.name}</option>)}
                      </select>
                    </div>
                    <div className="field"><label>{t('quantity')}</label><input type="number" step="0.01" min="0.01" value={line.quantityReceived} onChange={(e) => updateRecvLine(idx, 'quantityReceived', e.target.value)} required /></div>
                    <div className="field"><label>{t('unitCost')}</label><input type="number" step="0.01" min="0" value={line.unitCost} onChange={(e) => updateRecvLine(idx, 'unitCost', e.target.value)} required /></div>
                    <div className="field"><label>{t('batchNoOpt')}</label><input value={line.batchNumber} onChange={(e) => updateRecvLine(idx, 'batchNumber', e.target.value)} /></div>
                    <div className="field"><label>{t('expiryDateOpt')}</label><input type="date" value={line.expiryDate} onChange={(e) => updateRecvLine(idx, 'expiryDate', e.target.value)} /></div>
                    {recvForm.lines.length > 1 && (
                      <div className="field" style={{ justifyContent: 'flex-end' }}>
                        <button
                          type="button"
                          className="btn btn-danger btn-sm"
                          onClick={() => removeRecvLine(idx)}
                        >
                          {t('removeBtn')}
                        </button>
                      </div>
                    )}
                  </div>
                ))}

                <div className="btn-row">
                  <button
                    type="button"
                    className="btn btn-secondary btn-sm"
                    onClick={() => setRecvForm((prev) => ({ ...prev, lines: [...prev.lines, emptyRecvLine()] }))}
                  >
                    {t('addLineBtn')}
                  </button>
                  <button type="submit" className="btn btn-primary">{t('postModel19')}</button>
                </div>
              </form>
            </SectionCard>
          )}

          <SectionCard
            title={t('model19VouchersTitle')}
            actions={<button type="button" className="btn btn-secondary btn-sm" onClick={reload}>{t('refresh')}</button>}
          >
            {receiving.length === 0 ? (
              <div className="muted">{t('noVouchersYet')}</div>
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>{t('voucherNoCol')}</th>
                      <th>{t('date')}</th>
                      <th>{t('supplier')}</th>
                      <th>{t('invoiceNo')}</th>
                      <th>{t('itemsCol')}</th>
                      <th>{t('totalAmountCol')}</th>
                      <th>{t('status')}</th>
                      <th>{t('actions')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {receiving
                      .filter((v) =>
                        matchesSearch(
                          searchQuery,
                          v.voucherNumber,
                          v.supplierName,
                          v.invoiceNumber,
                          v.status,
                          v.receivedDate,
                          ...(v.items || []).flatMap((it) => [it.itemCode, it.itemName, it.shelfCode]),
                        ) && matchesStatus(statusFilter, v.status),
                      )
                      .map((v) => (
                      <tr key={v.id}>
                        <td><strong>{v.voucherNumber}</strong></td>
                        <td>{v.receivedDate}</td>
                        <td>{v.supplierName}</td>
                        <td>{v.invoiceNumber || '-'}</td>
                        <td>
                          {(v.items || []).map((it) => (
                            <div key={it.id} className="muted">
                              {it.itemCode} × {it.quantityReceived} @ {it.unitCost} ({it.shelfCode})
                            </div>
                          ))}
                        </td>
                        <td><strong>{v.totalAmount}</strong></td>
                        <td><StatusBadge value={v.status} /></td>
                        <td>
                          <button type="button" className="btn btn-secondary btn-sm" onClick={() => setSelectedVoucher({ kind: 'MODEL19', data: v })}>
                            {t('viewVoucherBtn')}
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </SectionCard>
        </>
      )}

      {effectiveTab === 'model22' && canViewVouchers && (
        <>
          {isStore && (
            <SectionCard title={t('model22Title')}>
              {issuableRequisitions.length === 0 && (
                <div className="banner banner-info">{t('noAuthorizedReqs')}</div>
              )}
              <form onSubmit={postModel22} className="form-grid">
                <div className="field">
                  <label>{t('authorizedReqLabel')}</label>
                  <select value={issueForm.requisitionId} onChange={(e) => handleSelectIssueReq(e.target.value)} required>
                    <option value="">{t('selectOption')}</option>
                    {issuableRequisitions.map((r) => (
                      <option key={r.id} value={r.id}>
                        {r.requisitionNumber} · {r.departmentCode} · {r.requestedByUsername} ({tStatus(r.status)})
                      </option>
                    ))}
                  </select>
                </div>
                <div className="field">
                  <label>{t('reqItemLabel')}</label>
                  <select value={issueForm.requisitionItemId} onChange={(e) => handleSelectIssueItem(e.target.value)} required disabled={!selectedRequisition}>
                    <option value="">{t('selectItem')}</option>
                    {selectableReqItems.map((it) => (
                      <option key={it.id} value={it.id}>
                        {it.itemCode} - {it.itemName} ({it.outstandingQuantity} {it.unitOfMeasure})
                      </option>
                    ))}
                  </select>
                </div>
                <div className="field">
                  <label>{t('activeShelf')}</label>
                  <select value={issueForm.shelfId} onChange={(e) => setIssueForm({ ...issueForm, shelfId: e.target.value })} required>
                    <option value="">{t('selectActiveShelf')}</option>
                    {activeShelves.map((s) => {
                      const avail = stockByShelfForSelectedItem.get(s.id)
                      return (
                        <option key={s.id} value={s.id}>
                          {s.shelfCode} - {s.name}{avail !== undefined ? ` (${t('available')}: ${avail})` : ''}
                        </option>
                      )
                    })}
                  </select>
                </div>
                <div className="field">
                  <label>{t('quantityIssued')}</label>
                  <input
                    type="number"
                    step="0.01"
                    min="0.01"
                    max={selectedReqItem ? selectedReqItem.outstandingQuantity : undefined}
                    value={issueForm.quantityIssued}
                    onChange={(e) => setIssueForm({ ...issueForm, quantityIssued: e.target.value })}
                    required
                  />
                </div>
                <div className="field"><label>{t('voucherNumberOpt')}</label><input value={issueForm.voucherNumber} onChange={(e) => setIssueForm({ ...issueForm, voucherNumber: e.target.value })} placeholder="M22-..." /></div>
                <div className="field"><label>{t('issueDate')}</label><input type="date" value={issueForm.issueDate} onChange={(e) => setIssueForm({ ...issueForm, issueDate: e.target.value })} /></div>
                <div className="field"><label>{t('remarks')}</label><input value={issueForm.remarks} onChange={(e) => setIssueForm({ ...issueForm, remarks: e.target.value })} /></div>
                <div className="field" style={{ justifyContent: 'flex-end' }}><button type="submit" className="btn btn-primary">{t('postModel22')}</button></div>
              </form>
            </SectionCard>
          )}

          <SectionCard
            title={t('model22VouchersTitle')}
            actions={<button type="button" className="btn btn-secondary btn-sm" onClick={reload}>{t('refresh')}</button>}
          >
            {issuing.length === 0 ? (
              <div className="muted">{t('noVouchersYet')}</div>
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>{t('voucherNoCol')}</th>
                      <th>{t('date')}</th>
                      <th>{t('requisitionNumber')}</th>
                      <th>{t('issuedToCol')}</th>
                      <th>{t('authorizedByCol')}</th>
                      <th>{t('itemsCol')}</th>
                      <th>{t('issuanceTypeCol')}</th>
                      <th>{t('status')}</th>
                      <th>{t('actions')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {issuing
                      .filter((v) =>
                        matchesSearch(
                          searchQuery,
                          v.voucherNumber,
                          v.requisitionNumber,
                          v.departmentCode,
                          v.issuedToUsername,
                          v.authorizedByUsername,
                          v.status,
                          ...(v.items || []).flatMap((it) => [it.itemCode, it.itemName, it.shelfCode]),
                        ) && matchesStatus(statusFilter, v.status, v.isPartial ? 'PARTIAL' : 'FULL'),
                      )
                      .map((v) => (
                      <tr key={v.id}>
                        <td><strong>{v.voucherNumber}</strong></td>
                        <td>{v.issueDate}</td>
                        <td>{v.requisitionNumber} ({v.departmentCode})</td>
                        <td>{v.issuedToUsername}</td>
                        <td>{v.authorizedByUsername}</td>
                        <td>
                          {(v.items || []).map((it) => (
                            <div key={it.id} className="muted">
                              {it.itemCode} × {it.quantityIssued} @ {it.unitCost} ({it.shelfCode})
                            </div>
                          ))}
                        </td>
                        <td><StatusBadge value={v.isPartial ? t('partialLabel') : t('fullLabel')} /></td>
                        <td><StatusBadge value={v.status} /></td>
                        <td>
                          <button type="button" className="btn btn-secondary btn-sm" onClick={() => setSelectedVoucher({ kind: 'MODEL22', data: v })}>
                            {t('viewVoucherBtn')}
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </SectionCard>
        </>
      )}

      {selectedVoucher && (
        <SectionCard
          title={`${selectedVoucher.kind === 'MODEL19' ? t('tabModel19') : t('tabModel22')} — ${selectedVoucher.data.voucherNumber}`}
          actions={
            <div className="btn-row">
              <button type="button" className="btn btn-secondary btn-sm" onClick={() => window.print()}>{t('printVoucherBtn')}</button>
              <button type="button" className="btn btn-secondary btn-sm" onClick={() => setSelectedVoucher(null)}>{t('close')}</button>
            </div>
          }
        >
          {selectedVoucher.kind === 'MODEL19' ? (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              <div className="muted">
                {t('supplier')}: <strong>{selectedVoucher.data.supplierName}</strong> · {t('invoiceNo')}: <strong>{selectedVoucher.data.invoiceNumber || '-'}</strong> · {t('date')}: <strong>{selectedVoucher.data.receivedDate}</strong> · {t('totalAmountCol')}: <strong>{selectedVoucher.data.totalAmount}</strong>
              </div>
              <div className="table-wrap">
                <table>
                  <thead><tr><th>{t('itemLabel')}</th><th>{t('shelf')}</th><th>{t('quantity')}</th><th>{t('unitCost')}</th><th>{t('totalAmountCol')}</th></tr></thead>
                  <tbody>
                    {(selectedVoucher.data.items || []).map((it) => (
                      <tr key={it.id}>
                        <td>{it.itemCode} - {it.itemName}</td>
                        <td>{it.shelfCode}</td>
                        <td>{it.quantityReceived}</td>
                        <td>{it.unitCost}</td>
                        <td><strong>{it.totalCost}</strong></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              <div className="muted">
                {t('requisitionNumber')}: <strong>{selectedVoucher.data.requisitionNumber}</strong> · {t('issuedToCol')}: <strong>{selectedVoucher.data.issuedToUsername}</strong> ({selectedVoucher.data.departmentCode}) · {t('authorizedByCol')}: <strong>{selectedVoucher.data.authorizedByUsername}</strong> · {t('date')}: <strong>{selectedVoucher.data.issueDate}</strong>
              </div>
              <div className="table-wrap">
                <table>
                  <thead><tr><th>{t('itemLabel')}</th><th>{t('shelf')}</th><th>{t('quantityIssued')}</th><th>{t('unitCost')}</th><th>{t('totalAmountCol')}</th></tr></thead>
                  <tbody>
                    {(selectedVoucher.data.items || []).map((it) => (
                      <tr key={it.id}>
                        <td>{it.itemCode} - {it.itemName}</td>
                        <td>{it.shelfCode}</td>
                        <td>{it.quantityIssued}</td>
                        <td>{it.unitCost}</td>
                        <td><strong>{it.totalCost}</strong></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </SectionCard>
      )}
    </div>
  )
}
