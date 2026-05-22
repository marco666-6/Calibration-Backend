using Dapper;
using Project.Application.Interfaces;
using Project.Domain.Entities;
using Project.Infrastructure.Data;

namespace Project.Infrastructure.Repositories;

public sealed class DepartmentRepository : BaseRepository<Department>, IDepartmentRepository
{
    public DepartmentRepository(IDbConnectionFactory connectionFactory)
        : base(connectionFactory) { }


    private const string BaseSelect = """
        SELECT
            d.department_id,
            d.department_code,
            d.department_name,
            d.is_active,
            d.created_at,
            d.updated_at
        FROM departments d
        """;

    public async Task<IEnumerable<Department>> GetAllAsync()
    {
        var sql = $"{BaseSelect} ORDER BY d.department_name";
        return await QueryAsync(sql);
    }


    public async Task<IEnumerable<Department>> GetAllActiveAsync()
    {
        var sql = $"{BaseSelect} WHERE d.is_active = 1 ORDER BY d.department_name";
        return await QueryAsync(sql);
    }


}