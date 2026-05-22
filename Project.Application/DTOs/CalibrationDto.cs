using Project.Application.Common;

namespace Project.Application.DTOs;

public sealed class EquipmentFilterParams : PaginationParams
{
    public string? Search { get; set; }
    public string? CalibType { get; set; }
    public string? Status { get; set; }
    public int? SectionId { get; set; }
}

public sealed record EquipmentDto(
    long Id,
    string Name,
    string ControlNo,
    string? SerialNo,
    string? Brand,
    string? Model,
    string? RangeValue,
    string? Location,
    int SectionId,
    int CalibInterval,
    DateOnly? LastCalibDate,
    int? LastCalibMonth,
    int? LastCalibYear,
    DateOnly? NextCalibDate,
    int? NextCalibMonth,
    int? NextCalibYear,
    string CalibType,
    string Status,
    string? OosReason,
    string? Remarks,
    DateTime CreatedAt,
    int? CreatedBy,
    DateTime? UpdatedAt,
    int? UpdatedBy);

public sealed record CreateEquipmentRequest(
    string Name,
    string ControlNo,
    string? SerialNo,
    string? Brand,
    string? Model,
    string? RangeValue,
    string? Location,
    int SectionId,
    int CalibInterval,
    DateOnly? LastCalibDate,
    string CalibType,
    string Status,
    string? OosReason,
    string? Remarks);

public sealed record UpdateEquipmentRequest(
    string Name,
    string ControlNo,
    string? SerialNo,
    string? Brand,
    string? Model,
    string? RangeValue,
    string? Location,
    int SectionId,
    int CalibInterval,
    DateOnly? LastCalibDate,
    string CalibType,
    string Status,
    string? OosReason,
    string? Remarks);

public sealed record SectionDto(
    int SectionId,
    string SectionCode,
    string SectionName,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record CreateSectionRequest(string SectionCode, string SectionName);
public sealed record UpdateSectionRequest(string SectionCode, string SectionName, bool IsActive);

public sealed record ExternalCompanyDto(
    long ExternalCompanyId,
    string CompanyName,
    string? ContactPerson,
    string? Phone,
    string? Email,
    string? Address,
    bool IsActive,
    DateTime CreatedAt,
    int? CreatedBy,
    DateTime? UpdatedAt,
    int? UpdatedBy);

public sealed record CreateExternalCompanyRequest(
    string CompanyName,
    string? ContactPerson,
    string? Phone,
    string? Email,
    string? Address);

public sealed record UpdateExternalCompanyRequest(
    string CompanyName,
    string? ContactPerson,
    string? Phone,
    string? Email,
    string? Address,
    bool IsActive);

public sealed record UserCalibrationRoleDto(
    long Id,
    int UserId,
    string CalibrationRole,
    bool IsActive,
    DateTime CreatedAt,
    int? CreatedBy,
    DateTime? UpdatedAt,
    int? UpdatedBy);

public sealed record SetUserCalibrationRolesRequest(IReadOnlyList<string> Roles);

public sealed record DueEquipmentDto(
    long EquipmentId,
    string EquipmentName,
    string ControlNo,
    string? SerialNo,
    string? Brand,
    string? Model,
    string? RangeValue,
    string? Location,
    int SectionId,
    int CalibInterval,
    DateOnly? LastCalibDate,
    DateOnly? NextCalibDate,
    string CalibType,
    string DueStatus);

public sealed record CalibrationDocumentTechnicianDto(
    long Id,
    int UserId,
    bool IsPic,
    string? Username,
    string? Email);

public sealed record CalibrationDocumentEquipmentDto(
    long Id,
    long EquipmentId,
    bool IsIncluded,
    string DueStatus,
    string? OverdueDateHandling,
    string EquipmentName,
    string ControlNo,
    string? SerialNo,
    string? Brand,
    string? Model,
    string? RangeValue,
    string? Location,
    int? SectionId,
    int CalibInterval,
    DateOnly? PreviousLastCalibDate,
    DateOnly? PlannedNextCalibDate,
    string? ResultStatus,
    DateOnly? ResultDate,
    string? OosReason,
    string? ResultRemark,
    DateOnly? FinalLastCalibDate,
    DateOnly? FinalNextCalibDate);

public sealed record CalibrationApprovalStepDto(
    long ApprovalStepId,
    int StepNo,
    string StepRole,
    int AssignedUserId,
    string? AssignedUsername,
    string? AssignedEmail,
    DateTime? ApprovedAt,
    int? ApprovedBy,
    DateTime? UndoneAt,
    int? UndoneBy);

public sealed record CalibrationDocumentDto(
    long CalibrationDocumentId,
    string CalibrationType,
    string Phase,
    long? SourcePlanId,
    int TargetMonth,
    int TargetYear,
    string Status,
    string? DocumentNo,
    long? ExternalCompanyId,
    string? ExternalCompanyName,
    DateTime? ApprovalOpensAt,
    DateTime? ApprovedAt,
    DateTime? ApprovalTimerEndsAt,
    DateTime? LockedAt,
    int? LockedBy,
    bool IsLocked,
    bool IsWorkflowOpen,
    string? PdfFilePath,
    DateTime? PdfGeneratedAt,
    string? Remarks,
    DateTime CreatedAt,
    int? CreatedBy,
    DateTime? UpdatedAt,
    int? UpdatedBy,
    IReadOnlyList<CalibrationDocumentTechnicianDto> Technicians,
    IReadOnlyList<CalibrationDocumentEquipmentDto> Equipment,
    IReadOnlyList<CalibrationApprovalStepDto> ApprovalSteps);

public sealed class CalibrationDocumentFilterParams : PaginationParams
{
    public string? CalibrationType { get; set; }
    public string? Phase { get; set; }
    public string? Status { get; set; }
    public int? TargetMonth { get; set; }
    public int? TargetYear { get; set; }
}

public sealed record CreateInternalCalibrationPlanRequest(
    int TargetMonth,
    int TargetYear,
    IReadOnlyList<long>? ExcludedEquipmentIds,
    IReadOnlyDictionary<long, string>? OverdueDateHandlingByEquipmentId,
    IReadOnlyList<int> TechnicianUserIds,
    int PicUserId,
    int CheckerUserId,
    int ApproverUserId,
    bool SaveAsDraft,
    string? Remarks);

public sealed record CreateExternalCalibrationPlanRequest(
    int TargetMonth,
    int TargetYear,
    IReadOnlyList<long>? ExcludedEquipmentIds,
    IReadOnlyDictionary<long, string>? OverdueDateHandlingByEquipmentId,
    long? ExternalCompanyId,
    string ExternalCompanyName,
    int CheckerUserId,
    int ApproverUserId,
    bool SaveAsDraft,
    string? Remarks);

public sealed record ToggleCalibrationEquipmentRequest(bool IsIncluded);
public sealed record UpdateOverdueDateHandlingRequest(string OverdueDateHandling);
public sealed record RecordCalibrationResultRequest(string ResultStatus, string? OosReason, string? ResultRemark);
public sealed record CalibrationApprovalActionRequest(string? Remarks);

public sealed record CalibrationPdfDto(string FileName, string ContentType, byte[] Content);
