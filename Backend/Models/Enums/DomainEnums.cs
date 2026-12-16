namespace DbptcSpms.Api.Domain.Enums;

public enum Role
{
    STREAM,
    SHOP_ASSISTANT,
    DEPARTMENT_HEAD,
    DEAN,
    FINANCE_OFFICER,
    STORE_OFFICER,
    TECHNICAL_COMMITTEE,
    SYSTEM_ADMIN
}

public enum ItemType
{
    CONSUMABLE,
    FIXED_ASSET
}

public enum ShelfStatus
{
    DRAFT,
    PENDING_APPROVAL,
    APPROVED,
    REJECTED,
    RETURNED_FOR_CORRECTION,
    ACTIVE,
    INACTIVE
}

public enum ShelfAction
{
    SUBMITTED,
    APPROVED,
    REJECTED,
    RETURNED_FOR_CORRECTION,
    RESUBMITTED,
    ACTIVATED,
    DEACTIVATED
}

public enum LedgerReferenceType
{
    MODEL_19_RECEIPT,
    MODEL_22_ISSUE,
    STOCK_TAKING_ADJUSTMENT
}

public enum VoucherStatus
{
    DRAFT,
    POSTED,
    CANCELLED
}

public enum RequisitionType
{
    MATERIAL,
    EQUIPMENT
}

public enum RequisitionStatus
{
    DRAFT,
    SUBMITTED,
    DEPT_HEAD_REVIEWED,
    CONSOLIDATED,
    DEAN_APPROVED,
    DEAN_REJECTED,
    FINANCE_VERIFIED,
    ISSUANCE_AUTHORIZED,
    PARTIALLY_ISSUED,
    FULFILLED,
    PURCHASE_REQUESTED,
    CANCELLED
}

public enum AvailabilityStatus
{
    UNCHECKED,
    AVAILABLE,
    PARTIALLY_AVAILABLE,
    UNAVAILABLE
}

public enum ApprovalStage
{
    STREAM_SUBMISSION,
    DEPT_HEAD_REVIEW,
    DEAN_APPROVAL,
    FINANCE_VERIFICATION,
    FINANCE_AUTHORIZATION,
    STORE_AVAILABILITY_CHECK
}

public enum ApprovalDecision
{
    SUBMITTED,
    APPROVED,
    REJECTED,
    MODIFIED,
    CONSOLIDATED,
    FORWARDED,
    VERIFIED,
    AUTHORIZED,
    RETURNED
}

public enum PurchaseRequisitionStatus
{
    DRAFT,
    SUBMITTED,
    DEAN_APPROVED,
    DEAN_REJECTED,
    ORDERED,
    PARTIALLY_RECEIVED,
    COMPLETED,
    CANCELLED
}

public enum AssetCondition
{
    NEW,
    GOOD,
    FAIR,
    DAMAGED,
    UNSERVICEABLE,
    LOST
}

public enum AssetStatus
{
    IN_STORE,
    ASSIGNED,
    IN_MAINTENANCE,
    RETURNED,
    DISPOSED,
    WRITTEN_OFF
}

public enum InspectionStatus
{
    PENDING_INSPECTION,
    INSPECTED
}

public enum ConditionReportStatus
{
    OPEN,
    UNDER_REVIEW,
    RESOLVED
}

public enum MaintenanceType
{
    PREVENTIVE,
    CORRECTIVE
}

public enum MaintenanceStatus
{
    SCHEDULED,
    IN_PROGRESS,
    COMPLETED,
    CANCELLED
}

public enum DepreciationMethod
{
    STRAIGHT_LINE,
    DECLINING_BALANCE
}

public enum CompensationReason
{
    DAMAGE,
    LOSS,
    SHORTAGE
}

public enum CompensationStatus
{
    ASSESSED,
    PARTIALLY_PAID,
    SETTLED,
    WAIVED
}

public enum StockTakingStatus
{
    PLANNED,
    IN_PROGRESS,
    COMPLETED,
    APPROVED
}

public enum MonthlyPlanStatus
{
    DRAFT,
    CALCULATED,
    FINANCE_AUTHORIZED,
    DISTRIBUTION_ORDERED,
    FULFILLED
}

public enum NotificationType
{
    REQUISITION_SUBMITTED,
    REQUISITION_APPROVED,
    REQUISITION_REJECTED,
    ISSUANCE_AUTHORIZED,
    SHELF_SUBMITTED,
    SHELF_DECISION,
    GOODS_RECEIVED,
    GOODS_ISSUED,
    PURCHASE_REQUEST,
    ASSET_EVENT,
    STOCK_TAKING,
    CONSUMABLE_PLAN,
    PASSWORD_RESET,
    DISPOSAL_DECISION,
    TECHNICAL_INSPECTION,
    WORKSHOP_ALERT,
    DEPT_HEAD_CHANGE,
    SYSTEM_LOCK,
    SYSTEM_ALERT
}

public enum PasswordResetStatus
{
    PENDING,
    APPROVED,
    REJECTED,
    USED,
    EXPIRED
}

public enum WorkshopBorrowerType
{
    STUDENT,
    TRAINER
}

public enum WorkshopTransactionStatus
{
    REQUESTED,
    ISSUED,
    PARTIALLY_RETURNED,
    RETURNED,
    DAMAGED_OR_LOST
}

public enum ClearanceStatus
{
    PENDING,
    CLEARED,
    BLOCKED
}

public enum TechnicalInspectionType
{
    NEW_PURCHASE_QUALITY,
    DAMAGED_ASSET_EVALUATION
}

public enum TechnicalInspectionOutcome
{
    ACCEPTED,
    REJECTED,
    REPAIRABLE,
    RECOMMEND_DISPOSAL
}

public enum DisposalAction
{
    MAINTENANCE,
    DISPOSAL,
    WRITE_OFF
}

public enum DisposalStatus
{
    REQUESTED,
    EVALUATED,
    DEAN_APPROVED,
    DEAN_REJECTED,
    EXECUTED
}

public enum DepartmentHeadChangeStatus
{
    PENDING,
    APPROVED,
    REJECTED
}

public enum PreviousHeadAction
{
    DEACTIVATE,
    REASSIGN_TO_STREAM
}

public enum LockScopeType
{
    FULL_SYSTEM,
    MODULE,
    DEPARTMENT,
    USER
}

public enum LockRequestStatus
{
    PENDING,
    APPROVED,
    REJECTED
}

public enum LockRequestAction
{
    LOCK,
    UNLOCK
}
