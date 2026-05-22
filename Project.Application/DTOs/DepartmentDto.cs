namespace Project.Application.DTOs;

  public sealed record DepartmentDto(
      int DepartmentId,
      string DepartmentCode,
      string DepartmentName,
      int? ManagerId,
      bool IsActive,
      DateTime CreatedAt,
      DateTime? UpdatedAt
  );

  public sealed record DepartmentSummaryDto(
      int DepartmentId,
      string DepartmentCode,
      string DepartmentName,
      bool IsActive
  );