using Project.Application.Common;
using Project.Application.DTOs;

namespace Project.Application.Interfaces;

public interface IDepartmentService
{
    Task<ApiResponse<IEnumerable<DepartmentSummaryDto>>> GetAllAsync(bool activeOnly = false);
}