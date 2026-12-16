namespace DbptcSpms.Api.Configuration;

public sealed class PolicyOptions
{
    public const string SectionName = "Policy";

    public string CostingMethod { get; set; } = "WEIGHTED_AVERAGE";
    public string DefaultDepreciationMethod { get; set; } = "STRAIGHT_LINE";
    public decimal DefaultSalvageValueRate { get; set; } = 0.05m;
    public decimal PurchaseApprovalThreshold { get; set; } = 0m;
    public bool AutoActivateApprovedShelf { get; set; } = false;
    public bool AllowStandaloneStreamRequisition { get; set; } = true;
    public string EvidenceStorageDir { get; set; } = "./uploads/evidence";
}
