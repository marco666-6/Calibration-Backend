using Project.Application.Common;
using Project.Application.DTOs;
using Project.Application.Interfaces;
using Project.Domain.Entities;
using Project.Domain.Enums;

namespace Project.Application.Services;

public sealed class EquipmentService : IEquipmentService
{
    private readonly IEquipmentRepository _equipmentRepository;
    private readonly ISectionRepository _sectionRepository;

    public EquipmentService(IEquipmentRepository equipmentRepository, ISectionRepository sectionRepository)
    {
        _equipmentRepository = equipmentRepository;
        _sectionRepository = sectionRepository;
    }

    public async Task<ApiResponse<PagedResult<EquipmentDto>>> GetPagedAsync(EquipmentFilterParams filters)
    {
        var (items, totalCount) = await _equipmentRepository.GetPagedAsync(filters);
        return ApiResponse<PagedResult<EquipmentDto>>.Ok(
            PagedResult<EquipmentDto>.Create(items.Select(MapEquipment), totalCount, filters));
    }

    public async Task<ApiResponse<IEnumerable<DueEquipmentDto>>> GetDueAsync(string calibrationType, int targetMonth, int targetYear)
    {
        if (!CalibrationTypes.All.Contains(calibrationType))
            return ApiResponse<IEnumerable<DueEquipmentDto>>.Fail("Calibration type must be Internal or External.");

        if (targetMonth is < 1 or > 12)
            return ApiResponse<IEnumerable<DueEquipmentDto>>.Fail("Target month must be between 1 and 12.");

        var equipment = await _equipmentRepository.GetDueAsync(calibrationType, targetMonth, targetYear);
        var items = equipment.Select(item => MapDue(item, targetMonth, targetYear));
        return ApiResponse<IEnumerable<DueEquipmentDto>>.Ok(items, "Due equipment retrieved successfully.");
    }

    public async Task<ApiResponse<EquipmentDto>> GetByIdAsync(long id)
    {
        var equipment = await _equipmentRepository.GetByIdAsync(id);
        return equipment == null
            ? ApiResponse<EquipmentDto>.NotFound("Equipment not found.")
            : ApiResponse<EquipmentDto>.Ok(MapEquipment(equipment));
    }

    public async Task<ApiResponse<EquipmentDto>> CreateAsync(CreateEquipmentRequest request, int currentUserId)
    {
        var validation = await ValidateEquipmentAsync(request.Name, request.ControlNo, request.SerialNo, request.SectionId, request.CalibInterval, request.CalibType, request.Status, request.OosReason);
        if (validation != null) return ApiResponse<EquipmentDto>.Fail(validation);

        if (await _equipmentRepository.ControlNoExistsAsync(request.ControlNo.Trim()))
            return ApiResponse<EquipmentDto>.Fail("Equipment control number already exists.");

        if (!string.IsNullOrWhiteSpace(request.SerialNo) && await _equipmentRepository.SerialNoExistsAsync(request.SerialNo.Trim()))
            return ApiResponse<EquipmentDto>.Fail("Equipment serial number already exists.");

        var equipment = new Equipment
        {
            Name = request.Name.Trim(),
            ControlNo = request.ControlNo.Trim(),
            SerialNo = Normalize(request.SerialNo),
            Brand = Normalize(request.Brand),
            Model = Normalize(request.Model),
            RangeValue = Normalize(request.RangeValue),
            Location = Normalize(request.Location),
            SectionId = request.SectionId,
            CalibInterval = request.CalibInterval,
            LastCalibDate = request.LastCalibDate,
            CalibType = request.CalibType.Trim(),
            Status = request.Status.Trim(),
            OosReason = Normalize(request.OosReason),
            Remarks = Normalize(request.Remarks),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = currentUserId
        };

        var id = await _equipmentRepository.CreateAsync(equipment);
        var created = await _equipmentRepository.GetByIdAsync(id);
        return ApiResponse<EquipmentDto>.Created(MapEquipment(created!), "Equipment created successfully.");
    }

    public async Task<ApiResponse<EquipmentDto>> UpdateAsync(long id, UpdateEquipmentRequest request, int currentUserId)
    {
        var existing = await _equipmentRepository.GetByIdAsync(id);
        if (existing == null) return ApiResponse<EquipmentDto>.NotFound("Equipment not found.");

        var validation = await ValidateEquipmentAsync(request.Name, request.ControlNo, request.SerialNo, request.SectionId, request.CalibInterval, request.CalibType, request.Status, request.OosReason);
        if (validation != null) return ApiResponse<EquipmentDto>.Fail(validation);

        if (await _equipmentRepository.ControlNoExistsAsync(request.ControlNo.Trim(), id))
            return ApiResponse<EquipmentDto>.Fail("Equipment control number already exists.");

        if (!string.IsNullOrWhiteSpace(request.SerialNo) && await _equipmentRepository.SerialNoExistsAsync(request.SerialNo.Trim(), id))
            return ApiResponse<EquipmentDto>.Fail("Equipment serial number already exists.");

        existing.Name = request.Name.Trim();
        existing.ControlNo = request.ControlNo.Trim();
        existing.SerialNo = Normalize(request.SerialNo);
        existing.Brand = Normalize(request.Brand);
        existing.Model = Normalize(request.Model);
        existing.RangeValue = Normalize(request.RangeValue);
        existing.Location = Normalize(request.Location);
        existing.SectionId = request.SectionId;
        existing.CalibInterval = request.CalibInterval;
        existing.LastCalibDate = request.LastCalibDate;
        existing.CalibType = request.CalibType.Trim();
        existing.Status = request.Status.Trim();
        existing.OosReason = Normalize(request.OosReason);
        existing.Remarks = Normalize(request.Remarks);
        existing.UpdatedAt = DateTime.UtcNow;
        existing.UpdatedBy = currentUserId;

        await _equipmentRepository.UpdateAsync(existing);
        var updated = await _equipmentRepository.GetByIdAsync(id);
        return ApiResponse<EquipmentDto>.Ok(MapEquipment(updated!), "Equipment updated successfully.");
    }

    public async Task<ApiResponse> DeleteAsync(long id)
    {
        var deleted = await _equipmentRepository.DeleteAsync(id);
        return deleted ? ApiResponse.Ok("Equipment deleted successfully.") : ApiResponse.NotFound("Equipment not found.");
    }

    private async Task<string?> ValidateEquipmentAsync(string name, string controlNo, string? serialNo, int sectionId, int interval, string calibType, string status, string? oosReason)
    {
        if (string.IsNullOrWhiteSpace(name)) return "Equipment name is required.";
        if (string.IsNullOrWhiteSpace(controlNo)) return "Equipment control number is required.";
        if (serialNo?.Trim().Length == 0) return "Serial number cannot be blank.";
        if (interval <= 0) return "Calibration interval must be greater than 0.";
        if (!CalibrationTypes.All.Contains(calibType)) return "Calibration type must be Internal or External.";
        if (!EquipmentStatuses.All.Contains(status)) return "Equipment status must be Active, Out Of Service, or Scrap.";
        if (status == EquipmentStatuses.OutOfService && string.IsNullOrWhiteSpace(oosReason)) return "OOS reason is required when equipment is Out Of Service.";
        if (await _sectionRepository.GetByIdAsync(sectionId) == null) return "Section was not found.";
        return null;
    }

    internal static EquipmentDto MapEquipment(Equipment item) => new(
        item.Id,
        item.Name,
        item.ControlNo,
        item.SerialNo,
        item.Brand,
        item.Model,
        item.RangeValue,
        item.Location,
        item.SectionId,
        item.CalibInterval,
        item.LastCalibDate,
        item.LastCalibMonth,
        item.LastCalibYear,
        item.NextCalibDate,
        item.NextCalibMonth,
        item.NextCalibYear,
        item.CalibType,
        item.Status,
        item.OosReason,
        item.Remarks,
        item.CreatedAt,
        item.CreatedBy,
        item.UpdatedAt,
        item.UpdatedBy);

    internal static DueEquipmentDto MapDue(Equipment item, int targetMonth, int targetYear)
    {
        var targetStart = new DateOnly(targetYear, targetMonth, 1);
        var targetEnd = new DateOnly(targetYear, targetMonth, DateTime.DaysInMonth(targetYear, targetMonth));
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var dueStatus = item.NextCalibDate switch
        {
            null => "Due",
            var date when date < today => "Overdue",
            var date when date < targetStart => "Will Be Overdue",
            var date when date <= targetEnd => "Due",
            _ => "Due"
        };

        return new DueEquipmentDto(
            item.Id,
            item.Name,
            item.ControlNo,
            item.SerialNo,
            item.Brand,
            item.Model,
            item.RangeValue,
            item.Location,
            item.SectionId,
            item.CalibInterval,
            item.LastCalibDate,
            item.NextCalibDate,
            item.CalibType,
            dueStatus);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class SectionService : ISectionService
{
    private readonly ISectionRepository _sectionRepository;

    public SectionService(ISectionRepository sectionRepository)
    {
        _sectionRepository = sectionRepository;
    }

    public async Task<ApiResponse<IEnumerable<SectionDto>>> GetAllAsync(bool activeOnly)
    {
        var sections = await _sectionRepository.GetAllAsync(activeOnly);
        return ApiResponse<IEnumerable<SectionDto>>.Ok(sections.Select(Map));
    }

    public async Task<ApiResponse<SectionDto>> CreateAsync(CreateSectionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.SectionCode)) return ApiResponse<SectionDto>.Fail("Section code is required.");
        if (string.IsNullOrWhiteSpace(request.SectionName)) return ApiResponse<SectionDto>.Fail("Section name is required.");
        if (await _sectionRepository.CodeExistsAsync(request.SectionCode.Trim())) return ApiResponse<SectionDto>.Fail("Section code already exists.");

        var section = new Section
        {
            SectionCode = request.SectionCode.Trim(),
            SectionName = request.SectionName.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var id = await _sectionRepository.CreateAsync(section);
        return ApiResponse<SectionDto>.Created(Map((await _sectionRepository.GetByIdAsync(id))!), "Section created successfully.");
    }

    public async Task<ApiResponse<SectionDto>> UpdateAsync(int id, UpdateSectionRequest request)
    {
        var section = await _sectionRepository.GetByIdAsync(id);
        if (section == null) return ApiResponse<SectionDto>.NotFound("Section not found.");
        if (string.IsNullOrWhiteSpace(request.SectionCode)) return ApiResponse<SectionDto>.Fail("Section code is required.");
        if (string.IsNullOrWhiteSpace(request.SectionName)) return ApiResponse<SectionDto>.Fail("Section name is required.");
        if (await _sectionRepository.CodeExistsAsync(request.SectionCode.Trim(), id)) return ApiResponse<SectionDto>.Fail("Section code already exists.");

        section.SectionCode = request.SectionCode.Trim();
        section.SectionName = request.SectionName.Trim();
        section.IsActive = request.IsActive;
        section.UpdatedAt = DateTime.UtcNow;
        await _sectionRepository.UpdateAsync(section);
        return ApiResponse<SectionDto>.Ok(Map((await _sectionRepository.GetByIdAsync(id))!), "Section updated successfully.");
    }

    private static SectionDto Map(Section item) =>
        new(item.SectionId, item.SectionCode, item.SectionName, item.IsActive, item.CreatedAt, item.UpdatedAt);
}

public sealed class ExternalCompanyService : IExternalCompanyService
{
    private readonly IExternalCompanyRepository _companyRepository;

    public ExternalCompanyService(IExternalCompanyRepository companyRepository)
    {
        _companyRepository = companyRepository;
    }

    public async Task<ApiResponse<IEnumerable<ExternalCompanyDto>>> GetAllAsync(bool activeOnly)
    {
        var companies = await _companyRepository.GetAllAsync(activeOnly);
        return ApiResponse<IEnumerable<ExternalCompanyDto>>.Ok(companies.Select(Map));
    }

    public async Task<ApiResponse<ExternalCompanyDto>> CreateAsync(CreateExternalCompanyRequest request, int currentUserId)
    {
        if (string.IsNullOrWhiteSpace(request.CompanyName)) return ApiResponse<ExternalCompanyDto>.Fail("Company name is required.");
        if (await _companyRepository.NameExistsAsync(request.CompanyName.Trim())) return ApiResponse<ExternalCompanyDto>.Fail("Company name already exists.");

        var company = new ExternalCompany
        {
            CompanyName = request.CompanyName.Trim(),
            ContactPerson = Normalize(request.ContactPerson),
            Phone = Normalize(request.Phone),
            Email = Normalize(request.Email),
            Address = Normalize(request.Address),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = currentUserId
        };
        var id = await _companyRepository.CreateAsync(company);
        return ApiResponse<ExternalCompanyDto>.Created(Map((await _companyRepository.GetByIdAsync(id))!), "External company created successfully.");
    }

    public async Task<ApiResponse<ExternalCompanyDto>> UpdateAsync(long id, UpdateExternalCompanyRequest request, int currentUserId)
    {
        var company = await _companyRepository.GetByIdAsync(id);
        if (company == null) return ApiResponse<ExternalCompanyDto>.NotFound("External company not found.");
        if (string.IsNullOrWhiteSpace(request.CompanyName)) return ApiResponse<ExternalCompanyDto>.Fail("Company name is required.");
        if (await _companyRepository.NameExistsAsync(request.CompanyName.Trim(), id)) return ApiResponse<ExternalCompanyDto>.Fail("Company name already exists.");

        company.CompanyName = request.CompanyName.Trim();
        company.ContactPerson = Normalize(request.ContactPerson);
        company.Phone = Normalize(request.Phone);
        company.Email = Normalize(request.Email);
        company.Address = Normalize(request.Address);
        company.IsActive = request.IsActive;
        company.UpdatedAt = DateTime.UtcNow;
        company.UpdatedBy = currentUserId;
        await _companyRepository.UpdateAsync(company);
        return ApiResponse<ExternalCompanyDto>.Ok(Map((await _companyRepository.GetByIdAsync(id))!), "External company updated successfully.");
    }

    private static ExternalCompanyDto Map(ExternalCompany item) =>
        new(item.ExternalCompanyId, item.CompanyName, item.ContactPerson, item.Phone, item.Email, item.Address, item.IsActive, item.CreatedAt, item.CreatedBy, item.UpdatedAt, item.UpdatedBy);

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class UserCalibrationRoleService : IUserCalibrationRoleService
{
    private readonly IUserRepository _userRepository;
    private readonly IUserCalibrationRoleRepository _roleRepository;

    public UserCalibrationRoleService(IUserRepository userRepository, IUserCalibrationRoleRepository roleRepository)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
    }

    public async Task<ApiResponse<IEnumerable<UserCalibrationRoleDto>>> GetByUserIdAsync(int userId)
    {
        if (await _userRepository.GetByIdAsync(userId) == null)
            return ApiResponse<IEnumerable<UserCalibrationRoleDto>>.NotFound("User not found.");

        var roles = await _roleRepository.GetByUserIdAsync(userId);
        return ApiResponse<IEnumerable<UserCalibrationRoleDto>>.Ok(roles.Select(Map));
    }

    public async Task<ApiResponse<IEnumerable<UserCalibrationRoleDto>>> ReplaceRolesAsync(int userId, SetUserCalibrationRolesRequest request, int currentUserId)
    {
        if (await _userRepository.GetByIdAsync(userId) == null)
            return ApiResponse<IEnumerable<UserCalibrationRoleDto>>.NotFound("User not found.");

        var roles = request.Roles
            .Select(role => role.Trim())
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var invalid = roles.Where(role => !CalibrationRoles.All.Contains(role)).ToList();
        if (invalid.Count > 0)
            return ApiResponse<IEnumerable<UserCalibrationRoleDto>>.Fail($"Unsupported calibration role(s): {string.Join(", ", invalid)}.");

        await _roleRepository.ReplaceRolesAsync(userId, roles, currentUserId);
        return await GetByUserIdAsync(userId);
    }

    private static UserCalibrationRoleDto Map(UserCalibrationRole item) =>
        new(item.Id, item.UserId, item.CalibrationRole, item.IsActive, item.CreatedAt, item.CreatedBy, item.UpdatedAt, item.UpdatedBy);
}

public sealed class CalibrationDocumentService : ICalibrationDocumentService
{
    private static readonly TimeSpan ApprovalUnlockWindow = TimeSpan.FromHours(6);

    private readonly ICalibrationDocumentRepository _documentRepository;
    private readonly IEquipmentRepository _equipmentRepository;
    private readonly IUserCalibrationRoleRepository _roleRepository;
    private readonly IExternalCompanyRepository _companyRepository;
    private readonly ICalibrationPdfService _pdfService;

    public CalibrationDocumentService(
        ICalibrationDocumentRepository documentRepository,
        IEquipmentRepository equipmentRepository,
        IUserCalibrationRoleRepository roleRepository,
        IExternalCompanyRepository companyRepository,
        ICalibrationPdfService pdfService)
    {
        _documentRepository = documentRepository;
        _equipmentRepository = equipmentRepository;
        _roleRepository = roleRepository;
        _companyRepository = companyRepository;
        _pdfService = pdfService;
    }

    public async Task<ApiResponse<PagedResult<CalibrationDocumentDto>>> GetPagedAsync(CalibrationDocumentFilterParams filters)
    {
        var (items, totalCount) = await _documentRepository.GetPagedAsync(filters);
        var dtos = new List<CalibrationDocumentDto>();
        foreach (var item in items)
            dtos.Add(await BuildDtoAsync(item));

        return ApiResponse<PagedResult<CalibrationDocumentDto>>.Ok(PagedResult<CalibrationDocumentDto>.Create(dtos, totalCount, filters));
    }

    public async Task<ApiResponse<CalibrationDocumentDto>> GetByIdAsync(long id)
    {
        var document = await _documentRepository.GetByIdAsync(id);
        return document == null
            ? ApiResponse<CalibrationDocumentDto>.NotFound("Calibration document not found.")
            : ApiResponse<CalibrationDocumentDto>.Ok(await BuildDtoAsync(document));
    }

    public async Task<ApiResponse<CalibrationDocumentDto>> CreateInternalPlanAsync(CreateInternalCalibrationPlanRequest request, int currentUserId)
    {
        var validation = await ValidateCommonPlanAsync(request.TargetMonth, request.TargetYear, currentUserId, request.CheckerUserId, request.ApproverUserId);
        if (validation != null) return ApiResponse<CalibrationDocumentDto>.Fail(validation);

        var technicians = request.TechnicianUserIds.Distinct().ToList();
        if (technicians.Count < 2) return ApiResponse<CalibrationDocumentDto>.Fail("Internal calibration plan requires at least 2 assigned technicians.");
        if (!technicians.Contains(request.PicUserId)) return ApiResponse<CalibrationDocumentDto>.Fail("PIC must be one of the assigned technicians.");

        var documentId = await CreatePlanAsync(
            CalibrationTypes.Internal,
            request.TargetMonth,
            request.TargetYear,
            request.ExcludedEquipmentIds,
            request.OverdueDateHandlingByEquipmentId,
            technicians.Select(id => (id, id == request.PicUserId)),
            null,
            null,
            currentUserId,
            request.CheckerUserId,
            request.ApproverUserId,
            request.SaveAsDraft,
            request.Remarks);

        return await GetByIdAsync(documentId);
    }

    public async Task<ApiResponse<CalibrationDocumentDto>> CreateExternalPlanAsync(CreateExternalCalibrationPlanRequest request, int currentUserId)
    {
        var validation = await ValidateCommonPlanAsync(request.TargetMonth, request.TargetYear, currentUserId, request.CheckerUserId, request.ApproverUserId);
        if (validation != null) return ApiResponse<CalibrationDocumentDto>.Fail(validation);
        if (string.IsNullOrWhiteSpace(request.ExternalCompanyName)) return ApiResponse<CalibrationDocumentDto>.Fail("External company name is required.");
        if (request.ExternalCompanyId.HasValue && await _companyRepository.GetByIdAsync(request.ExternalCompanyId.Value) == null)
            return ApiResponse<CalibrationDocumentDto>.Fail("External company was not found.");

        var documentId = await CreatePlanAsync(
            CalibrationTypes.External,
            request.TargetMonth,
            request.TargetYear,
            request.ExcludedEquipmentIds,
            request.OverdueDateHandlingByEquipmentId,
            [],
            request.ExternalCompanyId,
            request.ExternalCompanyName.Trim(),
            currentUserId,
            request.CheckerUserId,
            request.ApproverUserId,
            request.SaveAsDraft,
            request.Remarks);

        return await GetByIdAsync(documentId);
    }

    public async Task<ApiResponse<CalibrationDocumentDto>> ToggleEquipmentAsync(long documentId, long rowId, ToggleCalibrationEquipmentRequest request, int currentUserId)
    {
        var document = await _documentRepository.GetByIdAsync(documentId);
        var validation = ValidateEditable(document);
        if (validation != null) return ApiResponse<CalibrationDocumentDto>.Fail(validation);
        var updated = await _documentRepository.ToggleEquipmentAsync(documentId, rowId, request.IsIncluded, currentUserId);
        return updated ? await GetByIdAsync(documentId) : ApiResponse<CalibrationDocumentDto>.NotFound("Calibration equipment row not found.");
    }

    public async Task<ApiResponse<CalibrationDocumentDto>> UpdateOverdueHandlingAsync(long documentId, long rowId, UpdateOverdueDateHandlingRequest request, int currentUserId)
    {
        var document = await _documentRepository.GetByIdAsync(documentId);
        var validation = ValidateEditable(document);
        if (validation != null) return ApiResponse<CalibrationDocumentDto>.Fail(validation);
        if (!OverdueDateHandlingModes.All.Contains(request.OverdueDateHandling))
            return ApiResponse<CalibrationDocumentDto>.Fail("Overdue handling must be Use Actual Result Date or Use Persisted Next Calib Date.");
        var updated = await _documentRepository.UpdateOverdueHandlingAsync(documentId, rowId, request.OverdueDateHandling, currentUserId);
        return updated ? await GetByIdAsync(documentId) : ApiResponse<CalibrationDocumentDto>.NotFound("Calibration equipment row not found.");
    }

    public async Task<ApiResponse<CalibrationDocumentDto>> RecordResultAsync(long documentId, long rowId, RecordCalibrationResultRequest request, int currentUserId)
    {
        var document = await _documentRepository.GetByIdAsync(documentId);
        if (document == null) return ApiResponse<CalibrationDocumentDto>.NotFound("Calibration document not found.");
        if (document.IsLocked) return ApiResponse<CalibrationDocumentDto>.Fail("Locked calibration document cannot be edited.");
        if (document.Phase != CalibrationPhases.Actual) return ApiResponse<CalibrationDocumentDto>.Fail("Results can only be recorded on Actual calibration documents.");
        if (document.Status is not (CalibrationStatuses.Ongoing or CalibrationStatuses.Pending))
            return ApiResponse<CalibrationDocumentDto>.Fail("Results can only be recorded before Preparer approval.");
        if (request.ResultStatus is not ("OK" or "NG")) return ApiResponse<CalibrationDocumentDto>.Fail("Result status must be OK or NG.");
        if (request.ResultStatus == "NG" && string.IsNullOrWhiteSpace(request.OosReason)) return ApiResponse<CalibrationDocumentDto>.Fail("OOS reason is required for NG result.");

        var detail = await BuildDtoAsync(document);
        var row = detail.Equipment.FirstOrDefault(item => item.Id == rowId);
        if (row == null) return ApiResponse<CalibrationDocumentDto>.NotFound("Calibration equipment row not found.");

        var resultDate = ResolveResultDate(row);
        var updated = await _documentRepository.RecordResultAsync(
            documentId,
            rowId,
            request.ResultStatus,
            resultDate,
            Normalize(request.OosReason),
            Normalize(request.ResultRemark),
            currentUserId);

        return updated ? await GetByIdAsync(documentId) : ApiResponse<CalibrationDocumentDto>.Fail("Unable to record result.");
    }

    public async Task<ApiResponse<CalibrationDocumentDto>> UndoResultAsync(long documentId, long rowId, int currentUserId)
    {
        var document = await _documentRepository.GetByIdAsync(documentId);
        if (document == null) return ApiResponse<CalibrationDocumentDto>.NotFound("Calibration document not found.");
        if (document.IsLocked) return ApiResponse<CalibrationDocumentDto>.Fail("Locked calibration document cannot be edited.");
        if (document.Status is not (CalibrationStatuses.Ongoing or CalibrationStatuses.Pending))
            return ApiResponse<CalibrationDocumentDto>.Fail("Results can only be undone before Preparer approval.");
        var updated = await _documentRepository.UndoResultAsync(documentId, rowId, currentUserId);
        return updated ? await GetByIdAsync(documentId) : ApiResponse<CalibrationDocumentDto>.NotFound("Calibration equipment row not found.");
    }

    public async Task<ApiResponse<CalibrationDocumentDto>> ApproveAsync(long documentId, CalibrationApprovalActionRequest request, int currentUserId)
    {
        var document = await _documentRepository.GetByIdAsync(documentId);
        if (document == null) return ApiResponse<CalibrationDocumentDto>.NotFound("Calibration document not found.");
        if (document.IsLocked) return ApiResponse<CalibrationDocumentDto>.Fail("Locked calibration document cannot be approved.");

        var status = document.Status;
        if (document.Phase == CalibrationPhases.Actual && status == CalibrationStatuses.Ongoing)
        {
            if (document.ApprovalOpensAt.HasValue && DateTime.UtcNow < document.ApprovalOpensAt.Value)
                return ApiResponse<CalibrationDocumentDto>.Fail("Actual calibration approval is not open yet.");
            status = CalibrationStatuses.Pending;
        }

        var (stepNo, toStatus) = status switch
        {
            CalibrationStatuses.Pending => (1, CalibrationStatuses.Prepared),
            CalibrationStatuses.Prepared => (2, CalibrationStatuses.Checked),
            CalibrationStatuses.Checked => (3, CalibrationStatuses.Approved),
            _ => (0, string.Empty)
        };

        if (stepNo == 0) return ApiResponse<CalibrationDocumentDto>.Fail("Document is not waiting for approval.");
        var step = await _documentRepository.GetApprovalStepAsync(documentId, stepNo);
        if (step == null || step.AssignedUserId != currentUserId)
            return ApiResponse<CalibrationDocumentDto>.Fail("Current user is not assigned to this approval step.");

        if (document.Phase == CalibrationPhases.Actual && stepNo == 1)
        {
            var detail = await BuildDtoAsync(document);
            if (detail.Equipment.Where(item => item.IsIncluded).Any(item => item.ResultStatus is not ("OK" or "NG")))
                return ApiResponse<CalibrationDocumentDto>.Fail("All included equipment results must be recorded before approval.");
        }

        var timerEndsAt = toStatus == CalibrationStatuses.Approved
            ? DateTime.UtcNow.Add(ApprovalUnlockWindow)
            : (DateTime?)null;
        await _documentRepository.ApproveStepAsync(documentId, stepNo, currentUserId, status, toStatus, timerEndsAt, request.Remarks);
        return await GetByIdAsync(documentId);
    }

    public async Task<ApiResponse<CalibrationDocumentDto>> UndoApprovalAsync(long documentId, CalibrationApprovalActionRequest request, int currentUserId)
    {
        var document = await _documentRepository.GetByIdAsync(documentId);
        if (document == null) return ApiResponse<CalibrationDocumentDto>.NotFound("Calibration document not found.");
        if (document.IsLocked) return ApiResponse<CalibrationDocumentDto>.Fail("Locked calibration document cannot be changed.");

        var (stepNo, toStatus) = document.Status switch
        {
            CalibrationStatuses.Prepared => (1, CalibrationStatuses.Pending),
            CalibrationStatuses.Checked => (2, CalibrationStatuses.Prepared),
            CalibrationStatuses.Approved => (3, CalibrationStatuses.Checked),
            _ => (0, string.Empty)
        };
        if (stepNo == 0) return ApiResponse<CalibrationDocumentDto>.Fail("Current status cannot be undone.");
        if (document.Status == CalibrationStatuses.Approved && document.ApprovalTimerEndsAt <= DateTime.UtcNow)
            return ApiResponse<CalibrationDocumentDto>.Fail("Approval undo timer has ended.");

        var step = await _documentRepository.GetApprovalStepAsync(documentId, stepNo);
        if (step == null || step.AssignedUserId != currentUserId)
            return ApiResponse<CalibrationDocumentDto>.Fail("Current user is not assigned to undo this approval step.");

        await _documentRepository.UndoStepAsync(documentId, stepNo, currentUserId, document.Status, toStatus, request.Remarks);
        return await GetByIdAsync(documentId);
    }

    public async Task<ApiResponse<CalibrationDocumentDto>> RestartApprovalAsync(long documentId, CalibrationApprovalActionRequest request, int currentUserId)
    {
        var document = await _documentRepository.GetByIdAsync(documentId);
        if (document == null) return ApiResponse<CalibrationDocumentDto>.NotFound("Calibration document not found.");
        if (document.Status != CalibrationStatuses.Approved) return ApiResponse<CalibrationDocumentDto>.Fail("Only Approved documents can be restarted.");
        if (document.ApprovalTimerEndsAt <= DateTime.UtcNow) return ApiResponse<CalibrationDocumentDto>.Fail("Approval restart timer has ended.");
        var approver = await _documentRepository.GetApprovalStepAsync(documentId, 3);
        if (approver?.AssignedUserId != currentUserId) return ApiResponse<CalibrationDocumentDto>.Fail("Only the assigned Approver can restart approval.");

        await _documentRepository.RestartApprovalAsync(documentId, currentUserId, document.Status, request.Remarks);
        return await GetByIdAsync(documentId);
    }

    public async Task<ApiResponse<CalibrationDocumentDto>> LockAsync(long documentId, CalibrationApprovalActionRequest request, int currentUserId, bool autoLock = false)
    {
        var document = await _documentRepository.GetByIdAsync(documentId);
        if (document == null) return ApiResponse<CalibrationDocumentDto>.NotFound("Calibration document not found.");
        if (document.IsLocked) return ApiResponse<CalibrationDocumentDto>.Fail("Document is already locked.");
        if (document.Status != CalibrationStatuses.Approved) return ApiResponse<CalibrationDocumentDto>.Fail("Only Approved documents can be locked.");

        if (!autoLock)
        {
            var approver = await _documentRepository.GetApprovalStepAsync(documentId, 3);
            if (approver?.AssignedUserId != currentUserId) return ApiResponse<CalibrationDocumentDto>.Fail("Only the assigned Approver can lock this document.");
        }

        var dto = await BuildDtoAsync(document);
        var pdf = await _pdfService.GenerateAsync(dto, currentUserId);
        await _documentRepository.LockAsync(documentId, currentUserId, pdf.RelativePath, DateTime.UtcNow, autoLock ? "AutoLock" : "Lock");

        if (document.Phase == CalibrationPhases.Plan)
        {
            await _documentRepository.CreateActualFromPlanAsync(documentId, currentUserId);
        }
        else if (document.Phase == CalibrationPhases.Actual)
        {
            await ApplyActualLockEffectsAsync(dto, currentUserId);
            if (document.SourcePlanId.HasValue)
                await _documentRepository.CloseWorkflowAsync(document.SourcePlanId.Value);
        }

        return await GetByIdAsync(documentId);
    }

    public async Task<ApiResponse<CalibrationPdfDto>> GetPdfAsync(long documentId)
    {
        var document = await _documentRepository.GetByIdAsync(documentId);
        if (document == null) return ApiResponse<CalibrationPdfDto>.NotFound("Calibration document not found.");
        if (!document.IsLocked || string.IsNullOrWhiteSpace(document.PdfFilePath))
            return ApiResponse<CalibrationPdfDto>.Fail("PDF is only available after the document is locked.");
        var pdf = await _pdfService.ReadAsync(document);
        return pdf == null
            ? ApiResponse<CalibrationPdfDto>.NotFound("PDF file was not found.")
            : ApiResponse<CalibrationPdfDto>.Ok(pdf);
    }

    private async Task<long> CreatePlanAsync(
        string calibrationType,
        int targetMonth,
        int targetYear,
        IReadOnlyList<long>? excludedEquipmentIds,
        IReadOnlyDictionary<long, string>? overdueHandling,
        IEnumerable<(int UserId, bool IsPic)> technicians,
        long? externalCompanyId,
        string? externalCompanyName,
        int preparerUserId,
        int checkerUserId,
        int approverUserId,
        bool saveAsDraft,
        string? remarks)
    {
        var document = new CalibrationDocument
        {
            CalibrationType = calibrationType,
            Phase = CalibrationPhases.Plan,
            TargetMonth = targetMonth,
            TargetYear = targetYear,
            Status = saveAsDraft ? CalibrationStatuses.Draft : CalibrationStatuses.Pending,
            ExternalCompanyId = externalCompanyId,
            ExternalCompanyName = externalCompanyName,
            Remarks = Normalize(remarks),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = preparerUserId,
            UpdatedAt = DateTime.UtcNow,
            UpdatedBy = preparerUserId
        };

        var documentId = await _documentRepository.CreateDocumentAsync(document);
        var dueEquipment = (await _equipmentRepository.GetDueAsync(calibrationType, targetMonth, targetYear)).ToList();
        var excluded = (excludedEquipmentIds ?? []).ToHashSet();
        var rows = dueEquipment.Select(item =>
        {
            var due = EquipmentService.MapDue(item, targetMonth, targetYear);
            var handling = overdueHandling != null && overdueHandling.TryGetValue(item.Id, out var selected)
                ? selected
                : due.DueStatus is "Overdue" or "Will Be Overdue"
                    ? OverdueDateHandlingModes.UseActualResultDate
                    : null;

            return new CalibrationDocumentEquipment
            {
                CalibrationDocumentId = documentId,
                EquipmentId = item.Id,
                IsIncluded = !excluded.Contains(item.Id),
                DueStatus = due.DueStatus,
                OverdueDateHandling = handling,
                EquipmentName = item.Name,
                ControlNo = item.ControlNo,
                SerialNo = item.SerialNo,
                Brand = item.Brand,
                Model = item.Model,
                RangeValue = item.RangeValue,
                Location = item.Location,
                SectionId = item.SectionId,
                CalibInterval = item.CalibInterval,
                PreviousLastCalibDate = item.LastCalibDate,
                PlannedNextCalibDate = item.NextCalibDate,
                CreatedAt = DateTime.UtcNow
            };
        });

        await _documentRepository.AddEquipmentRowsAsync(documentId, rows);
        await _documentRepository.AddTechniciansAsync(documentId, technicians, preparerUserId);
        await _documentRepository.AddApprovalStepsAsync(documentId, preparerUserId, checkerUserId, approverUserId);
        return documentId;
    }

    private async Task<string?> ValidateCommonPlanAsync(int month, int year, int preparerUserId, int checkerUserId, int approverUserId)
    {
        if (month is < 1 or > 12) return "Target month must be between 1 and 12.";
        if (year < 2000) return "Target year is invalid.";
        if (!await _roleRepository.UserHasRoleAsync(preparerUserId, CalibrationRoles.Preparer)) return "Current user must have Preparer calibration role.";
        if (!await _roleRepository.UserHasRoleAsync(checkerUserId, CalibrationRoles.Checker)) return "Checker must have Checker calibration role.";
        if (!await _roleRepository.UserHasRoleAsync(approverUserId, CalibrationRoles.Approver)) return "Approver must have Approver calibration role.";
        return null;
    }

    private async Task<CalibrationDocumentDto> BuildDtoAsync(CalibrationDocument document)
    {
        var technicians = await _documentRepository.GetTechniciansAsync(document.CalibrationDocumentId);
        var equipment = await _documentRepository.GetEquipmentAsync(document.CalibrationDocumentId);
        var steps = await _documentRepository.GetApprovalStepsAsync(document.CalibrationDocumentId);

        return new CalibrationDocumentDto(
            document.CalibrationDocumentId,
            document.CalibrationType,
            document.Phase,
            document.SourcePlanId,
            document.TargetMonth,
            document.TargetYear,
            document.Status,
            document.DocumentNo,
            document.ExternalCompanyId,
            document.ExternalCompanyName,
            document.ApprovalOpensAt,
            document.ApprovedAt,
            document.ApprovalTimerEndsAt,
            document.LockedAt,
            document.LockedBy,
            document.IsLocked,
            document.IsWorkflowOpen,
            document.PdfFilePath,
            document.PdfGeneratedAt,
            document.Remarks,
            document.CreatedAt,
            document.CreatedBy,
            document.UpdatedAt,
            document.UpdatedBy,
            technicians.Select(MapTechnician).ToList(),
            equipment.Select(MapEquipmentRow).ToList(),
            steps.Select(MapStep).ToList());
    }

    private async Task ApplyActualLockEffectsAsync(CalibrationDocumentDto document, int currentUserId)
    {
        foreach (var row in document.Equipment.Where(item => item.IsIncluded && item.ResultStatus is "OK" or "NG" && item.FinalLastCalibDate.HasValue))
        {
            var status = row.ResultStatus == "NG" ? EquipmentStatuses.OutOfService : EquipmentStatuses.Active;
            var monthYear = $"{row.FinalLastCalibDate!.Value:MM/yyyy}";
            var remarks = string.IsNullOrWhiteSpace(row.ResultRemark)
                ? $"Last calibrated {monthYear}."
                : $"{row.ResultRemark.Trim()} Last calibrated {monthYear}.";

            await _equipmentRepository.UpdateAfterCalibrationLockAsync(
                row.EquipmentId,
                row.FinalLastCalibDate.Value,
                status,
                status == EquipmentStatuses.OutOfService ? row.OosReason : null,
                remarks,
                currentUserId);
        }
    }

    private static string? ValidateEditable(CalibrationDocument? document)
    {
        if (document == null) return "Calibration document not found.";
        if (document.IsLocked) return "Locked calibration document cannot be edited.";
        if (document.Status is CalibrationStatuses.Prepared or CalibrationStatuses.Checked or CalibrationStatuses.Approved)
            return "Calibration document cannot be edited after approval has started.";
        return null;
    }

    private static DateOnly ResolveResultDate(CalibrationDocumentEquipmentDto row)
    {
        if (row.OverdueDateHandling == OverdueDateHandlingModes.UsePersistedNextCalibDate && row.PlannedNextCalibDate.HasValue)
            return row.PlannedNextCalibDate.Value;

        return DateOnly.FromDateTime(DateTime.UtcNow);
    }

    private static CalibrationDocumentTechnicianDto MapTechnician(CalibrationDocumentTechnician item) =>
        new(item.Id, item.UserId, item.IsPic, item.Username, item.Email);

    private static CalibrationDocumentEquipmentDto MapEquipmentRow(CalibrationDocumentEquipment item) =>
        new(item.Id, item.EquipmentId, item.IsIncluded, item.DueStatus, item.OverdueDateHandling, item.EquipmentName, item.ControlNo, item.SerialNo, item.Brand, item.Model, item.RangeValue, item.Location, item.SectionId, item.CalibInterval, item.PreviousLastCalibDate, item.PlannedNextCalibDate, item.ResultStatus, item.ResultDate, item.OosReason, item.ResultRemark, item.FinalLastCalibDate, item.FinalNextCalibDate);

    private static CalibrationApprovalStepDto MapStep(CalibrationApprovalStep item) =>
        new(item.ApprovalStepId, item.StepNo, item.StepRole, item.AssignedUserId, item.AssignedUsername, item.AssignedEmail, item.ApprovedAt, item.ApprovedBy, item.UndoneAt, item.UndoneBy);

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
