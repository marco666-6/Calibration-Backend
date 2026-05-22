using Dapper;
using Project.Application.DTOs;
using Project.Application.Interfaces;
using Project.Domain.Entities;
using Project.Infrastructure.Data;

namespace Project.Infrastructure.Repositories;

public sealed class EquipmentRepository : BaseRepository<Equipment>, IEquipmentRepository
{
    public EquipmentRepository(IDbConnectionFactory connectionFactory) : base(connectionFactory) { }

    public async Task<(IEnumerable<Equipment> Items, int TotalCount)> GetPagedAsync(EquipmentFilterParams filters)
    {
        var where = new List<string>();
        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(filters.Search))
        {
            where.Add("(name LIKE @Search OR control_no LIKE @Search OR serial_no LIKE @Search OR brand LIKE @Search OR model LIKE @Search)");
            parameters.Add("Search", $"%{filters.Search.Trim()}%");
        }

        if (!string.IsNullOrWhiteSpace(filters.CalibType))
        {
            where.Add("calib_type = @CalibType");
            parameters.Add("CalibType", filters.CalibType.Trim());
        }

        if (!string.IsNullOrWhiteSpace(filters.Status))
        {
            where.Add("status = @Status");
            parameters.Add("Status", filters.Status.Trim());
        }

        if (filters.SectionId.HasValue)
        {
            where.Add("section_id = @SectionId");
            parameters.Add("SectionId", filters.SectionId.Value);
        }

        var whereClause = where.Count == 0 ? string.Empty : $"WHERE {string.Join(" AND ", where)}";
        parameters.Add("Offset", filters.Offset);
        parameters.Add("PageSize", filters.PageSize);

        var countSql = $"SELECT COUNT(*) FROM equipment {whereClause};";
        var dataSql = $"""
            SELECT *
            FROM equipment
            {whereClause}
            ORDER BY next_calib_date, control_no
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var connection = _connectionFactory.CreateConnection();
        var total = await connection.ExecuteScalarAsync<int>(countSql, parameters);
        var items = total == 0
            ? []
            : await connection.QueryAsync<Equipment>(dataSql, parameters);

        return (items, total);
    }

    public async Task<IEnumerable<Equipment>> GetDueAsync(string calibrationType, int targetMonth, int targetYear)
    {
        var targetEnd = new DateOnly(targetYear, targetMonth, DateTime.DaysInMonth(targetYear, targetMonth));
        const string sql = """
            SELECT *
            FROM equipment
            WHERE status = 'Active'
              AND calib_type = @CalibrationType
              AND next_calib_date IS NOT NULL
              AND next_calib_date <= @TargetEnd
            ORDER BY next_calib_date, control_no;
            """;

        return await QueryAsync(sql, new { CalibrationType = calibrationType, TargetEnd = targetEnd });
    }

    public Task<Equipment?> GetByIdAsync(long id) =>
        QuerySingleOrDefaultAsync("SELECT * FROM equipment WHERE id = @Id", new { Id = id });

    public async Task<bool> ControlNoExistsAsync(string controlNo, long? excludeId = null)
    {
        const string sql = """
            SELECT COUNT(1)
            FROM equipment
            WHERE control_no = @ControlNo
              AND (@ExcludeId IS NULL OR id <> @ExcludeId);
            """;

        return await ExecuteScalarAsync<int>(sql, new { ControlNo = controlNo, ExcludeId = excludeId }) > 0;
    }

    public async Task<bool> SerialNoExistsAsync(string serialNo, long? excludeId = null)
    {
        const string sql = """
            SELECT COUNT(1)
            FROM equipment
            WHERE serial_no = @SerialNo
              AND (@ExcludeId IS NULL OR id <> @ExcludeId);
            """;

        return await ExecuteScalarAsync<int>(sql, new { SerialNo = serialNo, ExcludeId = excludeId }) > 0;
    }

    public async Task<long> CreateAsync(Equipment equipment)
    {
        const string sql = """
            INSERT INTO equipment (
                name, control_no, serial_no, brand, model, range_value, location,
                section_id, calib_interval, last_calib_date, calib_type, status,
                oos_reason, remarks, created_at, created_by
            ) VALUES (
                @Name, @ControlNo, @SerialNo, @Brand, @Model, @RangeValue, @Location,
                @SectionId, @CalibInterval, @LastCalibDate, @CalibType, @Status,
                @OosReason, @Remarks, @CreatedAt, @CreatedBy
            );
            SELECT CAST(SCOPE_IDENTITY() AS BIGINT);
            """;

        return await ExecuteScalarAsync<long>(sql, equipment);
    }

    public async Task<bool> UpdateAsync(Equipment equipment)
    {
        const string sql = """
            UPDATE equipment SET
                name = @Name,
                control_no = @ControlNo,
                serial_no = @SerialNo,
                brand = @Brand,
                model = @Model,
                range_value = @RangeValue,
                location = @Location,
                section_id = @SectionId,
                calib_interval = @CalibInterval,
                last_calib_date = @LastCalibDate,
                calib_type = @CalibType,
                status = @Status,
                oos_reason = @OosReason,
                remarks = @Remarks,
                updated_at = @UpdatedAt,
                updated_by = @UpdatedBy
            WHERE id = @Id;
            """;

        return await ExecuteAsync(sql, equipment) > 0;
    }

    public async Task<bool> DeleteAsync(long id) =>
        await ExecuteAsync("DELETE FROM equipment WHERE id = @Id", new { Id = id }) > 0;

    public async Task UpdateAfterCalibrationLockAsync(long equipmentId, DateOnly lastCalibDate, string status, string? oosReason, string? remarks, int userId)
    {
        const string sql = """
            UPDATE equipment SET
                last_calib_date = @LastCalibDate,
                status = @Status,
                oos_reason = @OosReason,
                remarks = @Remarks,
                updated_at = @UpdatedAt,
                updated_by = @UpdatedBy
            WHERE id = @EquipmentId;
            """;

        await ExecuteAsync(sql, new
        {
            EquipmentId = equipmentId,
            LastCalibDate = lastCalibDate,
            Status = status,
            OosReason = oosReason,
            Remarks = remarks,
            UpdatedAt = DateTime.UtcNow,
            UpdatedBy = userId
        });
    }
}

public sealed class SectionRepository : BaseRepository<Section>, ISectionRepository
{
    public SectionRepository(IDbConnectionFactory connectionFactory) : base(connectionFactory) { }

    public Task<IEnumerable<Section>> GetAllAsync(bool activeOnly)
    {
        var sql = activeOnly
            ? "SELECT * FROM sections WHERE is_active = 1 ORDER BY section_name"
            : "SELECT * FROM sections ORDER BY section_name";
        return QueryAsync(sql);
    }

    public Task<Section?> GetByIdAsync(int id) =>
        QuerySingleOrDefaultAsync("SELECT * FROM sections WHERE section_id = @Id", new { Id = id });

    public async Task<bool> CodeExistsAsync(string code, int? excludeId = null)
    {
        const string sql = """
            SELECT COUNT(1)
            FROM sections
            WHERE section_code = @Code
              AND (@ExcludeId IS NULL OR section_id <> @ExcludeId);
            """;
        return await ExecuteScalarAsync<int>(sql, new { Code = code, ExcludeId = excludeId }) > 0;
    }

    public async Task<int> CreateAsync(Section section)
    {
        const string sql = """
            INSERT INTO sections (section_code, section_name, is_active, created_at)
            VALUES (@SectionCode, @SectionName, @IsActive, @CreatedAt);
            SELECT CAST(SCOPE_IDENTITY() AS INT);
            """;
        return await ExecuteScalarAsync<int>(sql, section);
    }

    public async Task<bool> UpdateAsync(Section section)
    {
        const string sql = """
            UPDATE sections SET
                section_code = @SectionCode,
                section_name = @SectionName,
                is_active = @IsActive,
                updated_at = @UpdatedAt
            WHERE section_id = @SectionId;
            """;
        return await ExecuteAsync(sql, section) > 0;
    }
}

public sealed class ExternalCompanyRepository : BaseRepository<ExternalCompany>, IExternalCompanyRepository
{
    public ExternalCompanyRepository(IDbConnectionFactory connectionFactory) : base(connectionFactory) { }

    public Task<IEnumerable<ExternalCompany>> GetAllAsync(bool activeOnly)
    {
        var sql = activeOnly
            ? "SELECT * FROM external_companies WHERE is_active = 1 ORDER BY company_name"
            : "SELECT * FROM external_companies ORDER BY company_name";
        return QueryAsync(sql);
    }

    public Task<ExternalCompany?> GetByIdAsync(long id) =>
        QuerySingleOrDefaultAsync("SELECT * FROM external_companies WHERE external_company_id = @Id", new { Id = id });

    public async Task<bool> NameExistsAsync(string name, long? excludeId = null)
    {
        const string sql = """
            SELECT COUNT(1)
            FROM external_companies
            WHERE company_name = @Name
              AND (@ExcludeId IS NULL OR external_company_id <> @ExcludeId);
            """;
        return await ExecuteScalarAsync<int>(sql, new { Name = name, ExcludeId = excludeId }) > 0;
    }

    public async Task<long> CreateAsync(ExternalCompany company)
    {
        const string sql = """
            INSERT INTO external_companies (
                company_name, contact_person, phone, email, address,
                is_active, created_at, created_by
            ) VALUES (
                @CompanyName, @ContactPerson, @Phone, @Email, @Address,
                @IsActive, @CreatedAt, @CreatedBy
            );
            SELECT CAST(SCOPE_IDENTITY() AS BIGINT);
            """;
        return await ExecuteScalarAsync<long>(sql, company);
    }

    public async Task<bool> UpdateAsync(ExternalCompany company)
    {
        const string sql = """
            UPDATE external_companies SET
                company_name = @CompanyName,
                contact_person = @ContactPerson,
                phone = @Phone,
                email = @Email,
                address = @Address,
                is_active = @IsActive,
                updated_at = @UpdatedAt,
                updated_by = @UpdatedBy
            WHERE external_company_id = @ExternalCompanyId;
            """;
        return await ExecuteAsync(sql, company) > 0;
    }
}

public sealed class UserCalibrationRoleRepository : BaseRepository<UserCalibrationRole>, IUserCalibrationRoleRepository
{
    public UserCalibrationRoleRepository(IDbConnectionFactory connectionFactory) : base(connectionFactory) { }

    public Task<IEnumerable<UserCalibrationRole>> GetByUserIdAsync(int userId) =>
        QueryAsync("SELECT * FROM user_calibration_roles WHERE user_id = @UserId ORDER BY calibration_role", new { UserId = userId });

    public async Task<bool> UserHasRoleAsync(int userId, string role)
    {
        const string sql = """
            SELECT COUNT(1)
            FROM user_calibration_roles
            WHERE user_id = @UserId
              AND calibration_role = @Role
              AND is_active = 1;
            """;
        return await ExecuteScalarAsync<int>(sql, new { UserId = userId, Role = role }) > 0;
    }

    public async Task ReplaceRolesAsync(int userId, IEnumerable<string> roles, int currentUserId)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var tx = connection.BeginTransaction();
        await connection.ExecuteAsync(
            "DELETE FROM user_calibration_roles WHERE user_id = @UserId",
            new { UserId = userId },
            tx);

        const string insertSql = """
            INSERT INTO user_calibration_roles (
                user_id, calibration_role, is_active, created_at, created_by
            ) VALUES (
                @UserId, @Role, 1, @Now, @CurrentUserId
            );
            """;

        foreach (var role in roles.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            await connection.ExecuteAsync(insertSql, new
            {
                UserId = userId,
                Role = role,
                Now = DateTime.UtcNow,
                CurrentUserId = currentUserId
            }, tx);
        }

        tx.Commit();
    }
}

public sealed class CalibrationDocumentRepository : BaseRepository<CalibrationDocument>, ICalibrationDocumentRepository
{
    public CalibrationDocumentRepository(IDbConnectionFactory connectionFactory) : base(connectionFactory) { }

    public async Task<(IEnumerable<CalibrationDocument> Items, int TotalCount)> GetPagedAsync(CalibrationDocumentFilterParams filters)
    {
        var where = new List<string>();
        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(filters.CalibrationType))
        {
            where.Add("calibration_type = @CalibrationType");
            parameters.Add("CalibrationType", filters.CalibrationType.Trim());
        }

        if (!string.IsNullOrWhiteSpace(filters.Phase))
        {
            where.Add("phase = @Phase");
            parameters.Add("Phase", filters.Phase.Trim());
        }

        if (!string.IsNullOrWhiteSpace(filters.Status))
        {
            where.Add("status = @Status");
            parameters.Add("Status", filters.Status.Trim());
        }

        if (filters.TargetMonth.HasValue)
        {
            where.Add("target_month = @TargetMonth");
            parameters.Add("TargetMonth", filters.TargetMonth.Value);
        }

        if (filters.TargetYear.HasValue)
        {
            where.Add("target_year = @TargetYear");
            parameters.Add("TargetYear", filters.TargetYear.Value);
        }

        var whereClause = where.Count == 0 ? string.Empty : $"WHERE {string.Join(" AND ", where)}";
        parameters.Add("Offset", filters.Offset);
        parameters.Add("PageSize", filters.PageSize);

        var countSql = $"SELECT COUNT(*) FROM calibration_documents {whereClause};";
        var dataSql = $"""
            SELECT *
            FROM calibration_documents
            {whereClause}
            ORDER BY target_year DESC, target_month DESC, calibration_document_id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var connection = _connectionFactory.CreateConnection();
        var total = await connection.ExecuteScalarAsync<int>(countSql, parameters);
        var items = total == 0
            ? []
            : await connection.QueryAsync<CalibrationDocument>(dataSql, parameters);
        return (items, total);
    }

    public Task<CalibrationDocument?> GetByIdAsync(long id) =>
        QuerySingleOrDefaultAsync("SELECT * FROM calibration_documents WHERE calibration_document_id = @Id", new { Id = id });

    public async Task<IEnumerable<CalibrationDocumentTechnician>> GetTechniciansAsync(long documentId)
    {
        const string sql = """
            SELECT
                t.*,
                u.username,
                u.email
            FROM calibration_document_technicians t
            LEFT JOIN users u ON u.user_id = t.user_id
            WHERE t.calibration_document_id = @DocumentId
            ORDER BY t.is_pic DESC, u.username;
            """;
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QueryAsync<CalibrationDocumentTechnician>(sql, new { DocumentId = documentId });
    }

    public async Task<IEnumerable<CalibrationDocumentEquipment>> GetEquipmentAsync(long documentId)
    {
        const string sql = "SELECT * FROM calibration_document_equipment WHERE calibration_document_id = @DocumentId ORDER BY planned_next_calib_date, control_no";
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QueryAsync<CalibrationDocumentEquipment>(sql, new { DocumentId = documentId });
    }

    public async Task<IEnumerable<CalibrationApprovalStep>> GetApprovalStepsAsync(long documentId)
    {
        const string sql = """
            SELECT
                s.*,
                u.username AS assigned_username,
                u.email AS assigned_email
            FROM calibration_approval_steps s
            LEFT JOIN users u ON u.user_id = s.assigned_user_id
            WHERE s.calibration_document_id = @DocumentId
            ORDER BY s.step_no;
            """;
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QueryAsync<CalibrationApprovalStep>(sql, new { DocumentId = documentId });
    }

    public async Task<long> CreateDocumentAsync(CalibrationDocument document)
    {
        const string sql = """
            INSERT INTO calibration_documents (
                calibration_type, phase, source_plan_id, target_month, target_year, status,
                document_no, external_company_id, external_company_name, approval_opens_at,
                remarks, created_at, created_by, updated_at, updated_by
            ) VALUES (
                @CalibrationType, @Phase, @SourcePlanId, @TargetMonth, @TargetYear, @Status,
                @DocumentNo, @ExternalCompanyId, @ExternalCompanyName, @ApprovalOpensAt,
                @Remarks, @CreatedAt, @CreatedBy, @UpdatedAt, @UpdatedBy
            );
            SELECT CAST(SCOPE_IDENTITY() AS BIGINT);
            """;
        return await ExecuteScalarAsync<long>(sql, document);
    }

    public async Task AddTechniciansAsync(long documentId, IEnumerable<(int UserId, bool IsPic)> technicians, int currentUserId)
    {
        const string sql = """
            INSERT INTO calibration_document_technicians (
                calibration_document_id, user_id, is_pic, assigned_at, assigned_by
            ) VALUES (
                @DocumentId, @UserId, @IsPic, @Now, @CurrentUserId
            );
            """;

        foreach (var technician in technicians)
            await ExecuteAsync(sql, new { DocumentId = documentId, technician.UserId, technician.IsPic, Now = DateTime.UtcNow, CurrentUserId = currentUserId });
    }

    public async Task AddEquipmentRowsAsync(long documentId, IEnumerable<CalibrationDocumentEquipment> rows)
    {
        const string sql = """
            INSERT INTO calibration_document_equipment (
                calibration_document_id, equipment_id, is_included, due_status,
                overdue_date_handling, equipment_name, control_no, serial_no, brand, model,
                range_value, location, section_id, calib_interval, previous_last_calib_date,
                planned_next_calib_date, created_at
            ) VALUES (
                @CalibrationDocumentId, @EquipmentId, @IsIncluded, @DueStatus,
                @OverdueDateHandling, @EquipmentName, @ControlNo, @SerialNo, @Brand, @Model,
                @RangeValue, @Location, @SectionId, @CalibInterval, @PreviousLastCalibDate,
                @PlannedNextCalibDate, @CreatedAt
            );
            """;

        foreach (var row in rows)
            await ExecuteAsync(sql, row);
    }

    public async Task AddApprovalStepsAsync(long documentId, int preparerUserId, int checkerUserId, int approverUserId)
    {
        const string sql = """
            INSERT INTO calibration_approval_steps (
                calibration_document_id, step_no, step_role, assigned_user_id, created_at
            ) VALUES (
                @DocumentId, @StepNo, @StepRole, @AssignedUserId, @Now
            );
            """;

        var now = DateTime.UtcNow;
        await ExecuteAsync(sql, new { DocumentId = documentId, StepNo = 1, StepRole = "Preparer", AssignedUserId = preparerUserId, Now = now });
        await ExecuteAsync(sql, new { DocumentId = documentId, StepNo = 2, StepRole = "Checker", AssignedUserId = checkerUserId, Now = now });
        await ExecuteAsync(sql, new { DocumentId = documentId, StepNo = 3, StepRole = "Approver", AssignedUserId = approverUserId, Now = now });
    }

    public async Task<bool> ToggleEquipmentAsync(long documentId, long rowId, bool isIncluded, int currentUserId)
    {
        const string sql = """
            UPDATE calibration_document_equipment SET
                is_included = @IsIncluded,
                updated_at = @Now,
                updated_by = @CurrentUserId
            WHERE calibration_document_id = @DocumentId
              AND id = @RowId;
            """;
        return await ExecuteAsync(sql, new { DocumentId = documentId, RowId = rowId, IsIncluded = isIncluded, Now = DateTime.UtcNow, CurrentUserId = currentUserId }) > 0;
    }

    public async Task<bool> UpdateOverdueHandlingAsync(long documentId, long rowId, string overdueDateHandling, int currentUserId)
    {
        const string sql = """
            UPDATE calibration_document_equipment SET
                overdue_date_handling = @OverdueDateHandling,
                updated_at = @Now,
                updated_by = @CurrentUserId
            WHERE calibration_document_id = @DocumentId
              AND id = @RowId;
            """;
        return await ExecuteAsync(sql, new { DocumentId = documentId, RowId = rowId, OverdueDateHandling = overdueDateHandling, Now = DateTime.UtcNow, CurrentUserId = currentUserId }) > 0;
    }

    public async Task<bool> RecordResultAsync(long documentId, long rowId, string resultStatus, DateOnly resultDate, string? oosReason, string? remark, int currentUserId)
    {
        const string sql = """
            UPDATE calibration_document_equipment SET
                result_status = @ResultStatus,
                result_date = @ResultDate,
                result_recorded_at = @Now,
                result_recorded_by = @CurrentUserId,
                result_undone_at = NULL,
                result_undone_by = NULL,
                oos_reason = @OosReason,
                result_remark = @Remark,
                final_last_calib_date = @ResultDate,
                final_next_calib_date = DATEADD(MONTH, calib_interval, @ResultDate),
                updated_at = @Now,
                updated_by = @CurrentUserId
            WHERE calibration_document_id = @DocumentId
              AND id = @RowId
              AND is_included = 1;
            """;
        return await ExecuteAsync(sql, new
        {
            DocumentId = documentId,
            RowId = rowId,
            ResultStatus = resultStatus,
            ResultDate = resultDate,
            OosReason = oosReason,
            Remark = remark,
            Now = DateTime.UtcNow,
            CurrentUserId = currentUserId
        }) > 0;
    }

    public async Task<bool> UndoResultAsync(long documentId, long rowId, int currentUserId)
    {
        const string sql = """
            UPDATE calibration_document_equipment SET
                result_status = NULL,
                result_date = NULL,
                result_recorded_at = NULL,
                result_recorded_by = NULL,
                result_undone_at = @Now,
                result_undone_by = @CurrentUserId,
                oos_reason = NULL,
                final_last_calib_date = NULL,
                final_next_calib_date = NULL,
                updated_at = @Now,
                updated_by = @CurrentUserId
            WHERE calibration_document_id = @DocumentId
              AND id = @RowId;
            """;
        return await ExecuteAsync(sql, new { DocumentId = documentId, RowId = rowId, Now = DateTime.UtcNow, CurrentUserId = currentUserId }) > 0;
    }

    public async Task<CalibrationApprovalStep?> GetApprovalStepAsync(long documentId, int stepNo)
    {
        const string sql = "SELECT * FROM calibration_approval_steps WHERE calibration_document_id = @DocumentId AND step_no = @StepNo";
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CalibrationApprovalStep>(sql, new { DocumentId = documentId, StepNo = stepNo });
    }

    public async Task ApproveStepAsync(long documentId, int stepNo, int currentUserId, string fromStatus, string toStatus, DateTime? timerEndsAt, string? remarks)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var tx = connection.BeginTransaction();
        var now = DateTime.UtcNow;
        await connection.ExecuteAsync("""
            UPDATE calibration_approval_steps SET
                approved_at = @Now,
                approved_by = @CurrentUserId,
                undone_at = NULL,
                undone_by = NULL,
                updated_at = @Now
            WHERE calibration_document_id = @DocumentId AND step_no = @StepNo;
            """, new { DocumentId = documentId, StepNo = stepNo, Now = now, CurrentUserId = currentUserId }, tx);

        await connection.ExecuteAsync("""
            UPDATE calibration_documents SET
                status = @ToStatus,
                approved_at = CASE WHEN @ToStatus = 'Approved' THEN @Now ELSE approved_at END,
                approval_timer_ends_at = @TimerEndsAt,
                updated_at = @Now,
                updated_by = @CurrentUserId
            WHERE calibration_document_id = @DocumentId;
            """, new { DocumentId = documentId, ToStatus = toStatus, TimerEndsAt = timerEndsAt, Now = now, CurrentUserId = currentUserId }, tx);

        await InsertEventAndHistoryAsync(connection, tx, documentId, stepNo, "Approve", currentUserId, fromStatus, toStatus, remarks);
        tx.Commit();
    }

    public async Task UndoStepAsync(long documentId, int stepNo, int currentUserId, string fromStatus, string toStatus, string? remarks)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var tx = connection.BeginTransaction();
        var now = DateTime.UtcNow;
        await connection.ExecuteAsync("""
            UPDATE calibration_approval_steps SET
                approved_at = NULL,
                approved_by = NULL,
                undone_at = @Now,
                undone_by = @CurrentUserId,
                updated_at = @Now
            WHERE calibration_document_id = @DocumentId AND step_no = @StepNo;
            """, new { DocumentId = documentId, StepNo = stepNo, Now = now, CurrentUserId = currentUserId }, tx);

        await connection.ExecuteAsync("""
            UPDATE calibration_documents SET
                status = @ToStatus,
                approved_at = NULL,
                approval_timer_ends_at = NULL,
                updated_at = @Now,
                updated_by = @CurrentUserId
            WHERE calibration_document_id = @DocumentId;
            """, new { DocumentId = documentId, ToStatus = toStatus, Now = now, CurrentUserId = currentUserId }, tx);

        await InsertEventAndHistoryAsync(connection, tx, documentId, stepNo, "Undo", currentUserId, fromStatus, toStatus, remarks);
        tx.Commit();
    }

    public async Task RestartApprovalAsync(long documentId, int currentUserId, string fromStatus, string? remarks)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var tx = connection.BeginTransaction();
        var now = DateTime.UtcNow;
        await connection.ExecuteAsync("""
            UPDATE calibration_approval_steps SET
                approved_at = NULL,
                approved_by = NULL,
                undone_at = @Now,
                undone_by = @CurrentUserId,
                updated_at = @Now
            WHERE calibration_document_id = @DocumentId;
            """, new { DocumentId = documentId, Now = now, CurrentUserId = currentUserId }, tx);

        await connection.ExecuteAsync("""
            UPDATE calibration_documents SET
                status = 'Pending',
                approved_at = NULL,
                approval_timer_ends_at = NULL,
                updated_at = @Now,
                updated_by = @CurrentUserId
            WHERE calibration_document_id = @DocumentId;
            """, new { DocumentId = documentId, Now = now, CurrentUserId = currentUserId }, tx);

        await InsertEventAndHistoryAsync(connection, tx, documentId, null, "Restart", currentUserId, fromStatus, "Pending", remarks);
        tx.Commit();
    }

    public async Task LockAsync(long documentId, int currentUserId, string? pdfFilePath, DateTime pdfGeneratedAt, string actionType)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var tx = connection.BeginTransaction();
        var now = DateTime.UtcNow;
        var previousStatus = await connection.ExecuteScalarAsync<string>(
            "SELECT status FROM calibration_documents WHERE calibration_document_id = @DocumentId",
            new { DocumentId = documentId },
            tx);

        await connection.ExecuteAsync("""
            UPDATE calibration_documents SET
                status = 'Locked',
                is_locked = 1,
                locked_at = @Now,
                locked_by = @CurrentUserId,
                pdf_file_path = @PdfFilePath,
                pdf_generated_at = @PdfGeneratedAt,
                updated_at = @Now,
                updated_by = @CurrentUserId
            WHERE calibration_document_id = @DocumentId;
            """, new { DocumentId = documentId, Now = now, CurrentUserId = currentUserId, PdfFilePath = pdfFilePath, PdfGeneratedAt = pdfGeneratedAt }, tx);

        if (!string.IsNullOrWhiteSpace(pdfFilePath))
        {
            await connection.ExecuteAsync("""
                INSERT INTO calibration_pdf_files (
                    calibration_document_id, file_name, file_path, generated_at, generated_by
                ) VALUES (
                    @DocumentId, @FileName, @FilePath, @PdfGeneratedAt, @CurrentUserId
                );
                """, new
                {
                    DocumentId = documentId,
                    FileName = Path.GetFileName(pdfFilePath),
                    FilePath = pdfFilePath,
                    PdfGeneratedAt = pdfGeneratedAt,
                    CurrentUserId = currentUserId
                }, tx);
        }

        await InsertEventAndHistoryAsync(connection, tx, documentId, null, actionType, currentUserId, previousStatus, "Locked", null);
        tx.Commit();
    }

    public async Task<long> CreateActualFromPlanAsync(long planId, int currentUserId)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var tx = connection.BeginTransaction();
        var plan = await connection.QuerySingleAsync<CalibrationDocument>(
            "SELECT * FROM calibration_documents WHERE calibration_document_id = @PlanId",
            new { PlanId = planId },
            tx);
        var now = DateTime.UtcNow;
        var lastDay = new DateTime(plan.TargetYear, plan.TargetMonth, DateTime.DaysInMonth(plan.TargetYear, plan.TargetMonth), 23, 59, 59, DateTimeKind.Utc);
        var approvalOpensAt = lastDay.AddDays(-14);

        var actualId = await connection.ExecuteScalarAsync<long>("""
            INSERT INTO calibration_documents (
                calibration_type, phase, source_plan_id, target_month, target_year, status,
                external_company_id, external_company_name, approval_opens_at,
                remarks, created_at, created_by, updated_at, updated_by
            ) VALUES (
                @CalibrationType, 'Actual', @PlanId, @TargetMonth, @TargetYear, 'Ongoing',
                @ExternalCompanyId, @ExternalCompanyName, @ApprovalOpensAt,
                @Remarks, @Now, @CurrentUserId, @Now, @CurrentUserId
            );
            SELECT CAST(SCOPE_IDENTITY() AS BIGINT);
            """, new
            {
                plan.CalibrationType,
                PlanId = planId,
                plan.TargetMonth,
                plan.TargetYear,
                plan.ExternalCompanyId,
                plan.ExternalCompanyName,
                ApprovalOpensAt = approvalOpensAt,
                plan.Remarks,
                Now = now,
                CurrentUserId = currentUserId
            }, tx);

        await connection.ExecuteAsync("""
            INSERT INTO calibration_document_equipment (
                calibration_document_id, equipment_id, is_included, due_status,
                overdue_date_handling, equipment_name, control_no, serial_no, brand, model,
                range_value, location, section_id, calib_interval, previous_last_calib_date,
                planned_next_calib_date, created_at
            )
            SELECT
                @ActualId, equipment_id, is_included, due_status,
                overdue_date_handling, equipment_name, control_no, serial_no, brand, model,
                range_value, location, section_id, calib_interval, previous_last_calib_date,
                planned_next_calib_date, @Now
            FROM calibration_document_equipment
            WHERE calibration_document_id = @PlanId
              AND is_included = 1;
            """, new { ActualId = actualId, PlanId = planId, Now = now }, tx);

        await connection.ExecuteAsync("""
            INSERT INTO calibration_document_technicians (
                calibration_document_id, user_id, is_pic, assigned_at, assigned_by
            )
            SELECT @ActualId, user_id, is_pic, @Now, @CurrentUserId
            FROM calibration_document_technicians
            WHERE calibration_document_id = @PlanId;
            """, new { ActualId = actualId, PlanId = planId, Now = now, CurrentUserId = currentUserId }, tx);

        await connection.ExecuteAsync("""
            INSERT INTO calibration_approval_steps (
                calibration_document_id, step_no, step_role, assigned_user_id, created_at
            )
            SELECT @ActualId, step_no, step_role, assigned_user_id, @Now
            FROM calibration_approval_steps
            WHERE calibration_document_id = @PlanId;
            """, new { ActualId = actualId, PlanId = planId, Now = now }, tx);

        tx.Commit();
        return actualId;
    }

    public Task CloseWorkflowAsync(long planId) =>
        ExecuteAsync("UPDATE calibration_documents SET is_workflow_open = 0 WHERE calibration_document_id IN (@PlanId, (SELECT calibration_document_id FROM calibration_documents WHERE source_plan_id = @PlanId AND phase = 'Actual'))", new { PlanId = planId });

    private static async Task InsertEventAndHistoryAsync(
        System.Data.IDbConnection connection,
        System.Data.IDbTransaction tx,
        long documentId,
        int? stepNo,
        string actionType,
        int currentUserId,
        string? fromStatus,
        string toStatus,
        string? remarks)
    {
        long? stepId = null;
        if (stepNo.HasValue)
        {
            stepId = await connection.ExecuteScalarAsync<long?>(
                "SELECT approval_step_id FROM calibration_approval_steps WHERE calibration_document_id = @DocumentId AND step_no = @StepNo",
                new { DocumentId = documentId, StepNo = stepNo.Value },
                tx);
        }

        await connection.ExecuteAsync("""
            INSERT INTO calibration_approval_events (
                calibration_document_id, approval_step_id, action_type, action_by,
                action_at, from_status, to_status, remarks
            ) VALUES (
                @DocumentId, @StepId, @ActionType, @CurrentUserId,
                @Now, @FromStatus, @ToStatus, @Remarks
            );
            """, new { DocumentId = documentId, StepId = stepId, ActionType = actionType, CurrentUserId = currentUserId, Now = DateTime.UtcNow, FromStatus = fromStatus, ToStatus = toStatus, Remarks = remarks }, tx);

        await connection.ExecuteAsync("""
            INSERT INTO calibration_status_history (
                calibration_document_id, from_status, to_status, changed_at, changed_by, reason
            ) VALUES (
                @DocumentId, @FromStatus, @ToStatus, @Now, @CurrentUserId, @Remarks
            );
            """, new { DocumentId = documentId, FromStatus = fromStatus, ToStatus = toStatus, Now = DateTime.UtcNow, CurrentUserId = currentUserId, Remarks = remarks }, tx);
    }
}
