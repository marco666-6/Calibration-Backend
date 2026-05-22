namespace Project.Domain.Entities;

public sealed class UserCalibrationRole
{
    public long Id { get; set; }
    public int UserId { get; set; }
    public string CalibrationRole { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
}

public sealed class Section
{
    public int SectionId { get; set; }
    public string SectionCode { get; set; } = string.Empty;
    public string SectionName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class Equipment
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ControlNo { get; set; } = string.Empty;
    public string? SerialNo { get; set; }
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public string? RangeValue { get; set; }
    public string? Location { get; set; }
    public int SectionId { get; set; }
    public int CalibInterval { get; set; }
    public DateOnly? LastCalibDate { get; set; }
    public int? LastCalibMonth { get; set; }
    public int? LastCalibYear { get; set; }
    public DateOnly? NextCalibDate { get; set; }
    public int? NextCalibMonth { get; set; }
    public int? NextCalibYear { get; set; }
    public string CalibType { get; set; } = "Internal";
    public string Status { get; set; } = "Active";
    public string? OosReason { get; set; }
    public string? Remarks { get; set; }
    public DateTime CreatedAt { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
}

public sealed class ExternalCompany
{
    public long ExternalCompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
}

public sealed class CalibrationDocument
{
    public long CalibrationDocumentId { get; set; }
    public string CalibrationType { get; set; } = "Internal";
    public string Phase { get; set; } = "Plan";
    public long? SourcePlanId { get; set; }
    public int TargetMonth { get; set; }
    public int TargetYear { get; set; }
    public string Status { get; set; } = "Draft";
    public string? DocumentNo { get; set; }
    public long? ExternalCompanyId { get; set; }
    public string? ExternalCompanyName { get; set; }
    public DateTime? ApprovalOpensAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? ApprovalTimerEndsAt { get; set; }
    public DateTime? LockedAt { get; set; }
    public int? LockedBy { get; set; }
    public bool IsLocked { get; set; }
    public bool IsWorkflowOpen { get; set; } = true;
    public string? PdfFilePath { get; set; }
    public DateTime? PdfGeneratedAt { get; set; }
    public string? Remarks { get; set; }
    public DateTime CreatedAt { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
}

public sealed class CalibrationDocumentTechnician
{
    public long Id { get; set; }
    public long CalibrationDocumentId { get; set; }
    public int UserId { get; set; }
    public bool IsPic { get; set; }
    public DateTime AssignedAt { get; set; }
    public int? AssignedBy { get; set; }
    public string? Username { get; set; }
    public string? Email { get; set; }
}

public sealed class CalibrationDocumentEquipment
{
    public long Id { get; set; }
    public long CalibrationDocumentId { get; set; }
    public long EquipmentId { get; set; }
    public bool IsIncluded { get; set; } = true;
    public string DueStatus { get; set; } = "Due";
    public string? OverdueDateHandling { get; set; }
    public string EquipmentName { get; set; } = string.Empty;
    public string ControlNo { get; set; } = string.Empty;
    public string? SerialNo { get; set; }
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public string? RangeValue { get; set; }
    public string? Location { get; set; }
    public int? SectionId { get; set; }
    public int CalibInterval { get; set; }
    public DateOnly? PreviousLastCalibDate { get; set; }
    public DateOnly? PlannedNextCalibDate { get; set; }
    public string? ResultStatus { get; set; }
    public DateOnly? ResultDate { get; set; }
    public DateTime? ResultRecordedAt { get; set; }
    public int? ResultRecordedBy { get; set; }
    public DateTime? ResultUndoneAt { get; set; }
    public int? ResultUndoneBy { get; set; }
    public string? OosReason { get; set; }
    public string? ResultRemark { get; set; }
    public DateOnly? FinalLastCalibDate { get; set; }
    public DateOnly? FinalNextCalibDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
}

public sealed class CalibrationApprovalStep
{
    public long ApprovalStepId { get; set; }
    public long CalibrationDocumentId { get; set; }
    public int StepNo { get; set; }
    public string StepRole { get; set; } = string.Empty;
    public int AssignedUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public int? ApprovedBy { get; set; }
    public DateTime? UndoneAt { get; set; }
    public int? UndoneBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? AssignedUsername { get; set; }
    public string? AssignedEmail { get; set; }
}

public sealed class CalibrationApprovalEvent
{
    public long ApprovalEventId { get; set; }
    public long CalibrationDocumentId { get; set; }
    public long? ApprovalStepId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public int ActionBy { get; set; }
    public DateTime ActionAt { get; set; }
    public string? FromStatus { get; set; }
    public string? ToStatus { get; set; }
    public string? Remarks { get; set; }
}

public sealed class CalibrationPdfFile
{
    public long PdfFileId { get; set; }
    public long CalibrationDocumentId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/pdf";
    public DateTime GeneratedAt { get; set; }
    public int? GeneratedBy { get; set; }
    public bool IsOfficialLockedRecord { get; set; } = true;
}
