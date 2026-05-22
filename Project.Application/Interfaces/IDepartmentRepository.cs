using Project.Domain.Entities;

namespace Project.Application.Interfaces;

public interface IDepartmentRepository
{
    Task<IEnumerable<Department>> GetAllAsync();
    Task<IEnumerable<Department>> GetAllActiveAsync();
}