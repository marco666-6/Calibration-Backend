using FluentValidation;
using Project.Application.Common;
using Project.Application.DTOs;
using Project.Application.Interfaces;
using Project.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Project.Application.Services;

/// <inheritdoc cref="IDepartmentService"/>
public sealed class DepartmentService : IDepartmentService
{
    private readonly IDepartmentRepository _departmentRepo;
    private readonly ILogger<DepartmentService> _logger;

    public DepartmentService(
        IDepartmentRepository departmentRepo,
        ILogger<DepartmentService> logger)
    {
        _departmentRepo = departmentRepo;
        _logger = logger;
    }


    public async Task<ApiResponse<IEnumerable<DepartmentSummaryDto>>> GetAllAsync(
        bool activeOnly = false)
    {
        var departments = activeOnly
            ? await _departmentRepo.GetAllActiveAsync()
            : await _departmentRepo.GetAllAsync();

        var dtos = departments.Select(d => new DepartmentSummaryDto(
            d.DepartmentId,
            d.DepartmentCode,
            d.DepartmentName,
            d.IsActive));

        return ApiResponse<IEnumerable<DepartmentSummaryDto>>.Ok(dtos);
    }




    private static DepartmentDto MapToDto(Department d) => new(
        d.DepartmentId,
        d.DepartmentCode,
        d.DepartmentName,
        null,
        d.IsActive,
        d.CreatedAt,
        d.UpdatedAt);
}