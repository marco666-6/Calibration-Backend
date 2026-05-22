using Project.Application.Common;
using Project.Application.DTOs;
using Project.Domain.Entities;

namespace Project.Application.Interfaces;

public interface IEquipmentRepository
{
    Task<(IEnumerable<Equipment> Items, int TotalCount)> GetPagedAsync(EquipmentFilterParams filters);
    Task<IEnumerable<Equipment>> GetDueAsync(string calibrationType, int targetMonth, int targetYear);
    Task<Equipment?> GetByIdAsync(long id);
    Task<bool> ControlNoExistsAsync(string controlNo, long? excludeId = null);
    Task<bool> SerialNoExistsAsync(string serialNo, long? excludeId = null);
    Task<long> CreateAsync(Equipment equipment);
    Task<bool> UpdateAsync(Equipment equipment);
    Task<bool> DeleteAsync(long id);
    Task UpdateAfterCalibrationLockAsync(long equipmentId, DateOnly lastCalibDate, string status, string? oosReason, string? remarks, int userId);
}

public interface IEquipmentService
{
    Task<ApiResponse<PagedResult<EquipmentDto>>> GetPagedAsync(EquipmentFilterParams filters);
    Task<ApiResponse<IEnumerable<DueEquipmentDto>>> GetDueAsync(string calibrationType, int targetMonth, int targetYear);
    Task<ApiResponse<EquipmentDto>> GetByIdAsync(long id);
    Task<ApiResponse<EquipmentDto>> CreateAsync(CreateEquipmentRequest request, int currentUserId);
    Task<ApiResponse<EquipmentDto>> UpdateAsync(long id, UpdateEquipmentRequest request, int currentUserId);
    Task<ApiResponse> DeleteAsync(long id);
}

public interface ISectionRepository
{
    Task<IEnumerable<Section>> GetAllAsync(bool activeOnly);
    Task<Section?> GetByIdAsync(int id);
    Task<bool> CodeExistsAsync(string code, int? excludeId = null);
    Task<int> CreateAsync(Section section);
    Task<bool> UpdateAsync(Section section);
}

public interface ISectionService
{
    Task<ApiResponse<IEnumerable<SectionDto>>> GetAllAsync(bool activeOnly);
    Task<ApiResponse<SectionDto>> CreateAsync(CreateSectionRequest request);
    Task<ApiResponse<SectionDto>> UpdateAsync(int id, UpdateSectionRequest request);
}

public interface IExternalCompanyRepository
{
    Task<IEnumerable<ExternalCompany>> GetAllAsync(bool activeOnly);
    Task<ExternalCompany?> GetByIdAsync(long id);
    Task<bool> NameExistsAsync(string name, long? excludeId = null);
    Task<long> CreateAsync(ExternalCompany company);
    Task<bool> UpdateAsync(ExternalCompany company);
}

public interface IExternalCompanyService
{
    Task<ApiResponse<IEnumerable<ExternalCompanyDto>>> GetAllAsync(bool activeOnly);
    Task<ApiResponse<ExternalCompanyDto>> CreateAsync(CreateExternalCompanyRequest request, int currentUserId);
    Task<ApiResponse<ExternalCompanyDto>> UpdateAsync(long id, UpdateExternalCompanyRequest request, int currentUserId);
}

public interface IUserCalibrationRoleRepository
{
    Task<IEnumerable<UserCalibrationRole>> GetByUserIdAsync(int userId);
    Task<bool> UserHasRoleAsync(int userId, string role);
    Task ReplaceRolesAsync(int userId, IEnumerable<string> roles, int currentUserId);
}

public interface IUserCalibrationRoleService
{
    Task<ApiResponse<IEnumerable<UserCalibrationRoleDto>>> GetByUserIdAsync(int userId);
    Task<ApiResponse<IEnumerable<UserCalibrationRoleDto>>> ReplaceRolesAsync(int userId, SetUserCalibrationRolesRequest request, int currentUserId);
}

public interface ICalibrationDocumentRepository
{
    Task<(IEnumerable<CalibrationDocument> Items, int TotalCount)> GetPagedAsync(CalibrationDocumentFilterParams filters);
    Task<CalibrationDocument?> GetByIdAsync(long id);
    Task<IEnumerable<CalibrationDocumentTechnician>> GetTechniciansAsync(long documentId);
    Task<IEnumerable<CalibrationDocumentEquipment>> GetEquipmentAsync(long documentId);
    Task<IEnumerable<CalibrationApprovalStep>> GetApprovalStepsAsync(long documentId);
    Task<long> CreateDocumentAsync(CalibrationDocument document);
    Task AddTechniciansAsync(long documentId, IEnumerable<(int UserId, bool IsPic)> technicians, int currentUserId);
    Task AddEquipmentRowsAsync(long documentId, IEnumerable<CalibrationDocumentEquipment> rows);
    Task AddApprovalStepsAsync(long documentId, int preparerUserId, int checkerUserId, int approverUserId);
    Task<bool> ToggleEquipmentAsync(long documentId, long rowId, bool isIncluded, int currentUserId);
    Task<bool> UpdateOverdueHandlingAsync(long documentId, long rowId, string overdueDateHandling, int currentUserId);
    Task<bool> RecordResultAsync(long documentId, long rowId, string resultStatus, DateOnly resultDate, string? oosReason, string? remark, int currentUserId);
    Task<bool> UndoResultAsync(long documentId, long rowId, int currentUserId);
    Task<CalibrationApprovalStep?> GetApprovalStepAsync(long documentId, int stepNo);
    Task ApproveStepAsync(long documentId, int stepNo, int currentUserId, string fromStatus, string toStatus, DateTime? timerEndsAt, string? remarks);
    Task UndoStepAsync(long documentId, int stepNo, int currentUserId, string fromStatus, string toStatus, string? remarks);
    Task RestartApprovalAsync(long documentId, int currentUserId, string fromStatus, string? remarks);
    Task LockAsync(long documentId, int currentUserId, string? pdfFilePath, DateTime pdfGeneratedAt, string actionType);
    Task<long> CreateActualFromPlanAsync(long planId, int currentUserId);
    Task CloseWorkflowAsync(long planId);
}

public interface ICalibrationDocumentService
{
    Task<ApiResponse<PagedResult<CalibrationDocumentDto>>> GetPagedAsync(CalibrationDocumentFilterParams filters);
    Task<ApiResponse<CalibrationDocumentDto>> GetByIdAsync(long id);
    Task<ApiResponse<CalibrationDocumentDto>> CreateInternalPlanAsync(CreateInternalCalibrationPlanRequest request, int currentUserId);
    Task<ApiResponse<CalibrationDocumentDto>> CreateExternalPlanAsync(CreateExternalCalibrationPlanRequest request, int currentUserId);
    Task<ApiResponse<CalibrationDocumentDto>> ToggleEquipmentAsync(long documentId, long rowId, ToggleCalibrationEquipmentRequest request, int currentUserId);
    Task<ApiResponse<CalibrationDocumentDto>> UpdateOverdueHandlingAsync(long documentId, long rowId, UpdateOverdueDateHandlingRequest request, int currentUserId);
    Task<ApiResponse<CalibrationDocumentDto>> RecordResultAsync(long documentId, long rowId, RecordCalibrationResultRequest request, int currentUserId);
    Task<ApiResponse<CalibrationDocumentDto>> UndoResultAsync(long documentId, long rowId, int currentUserId);
    Task<ApiResponse<CalibrationDocumentDto>> ApproveAsync(long documentId, CalibrationApprovalActionRequest request, int currentUserId);
    Task<ApiResponse<CalibrationDocumentDto>> UndoApprovalAsync(long documentId, CalibrationApprovalActionRequest request, int currentUserId);
    Task<ApiResponse<CalibrationDocumentDto>> RestartApprovalAsync(long documentId, CalibrationApprovalActionRequest request, int currentUserId);
    Task<ApiResponse<CalibrationDocumentDto>> LockAsync(long documentId, CalibrationApprovalActionRequest request, int currentUserId, bool autoLock = false);
    Task<ApiResponse<CalibrationPdfDto>> GetPdfAsync(long documentId);
}

public interface ICalibrationPdfService
{
    Task<(string RelativePath, string FileName)> GenerateAsync(CalibrationDocumentDto document, int currentUserId);
    Task<CalibrationPdfDto?> ReadAsync(CalibrationDocument document);
}
