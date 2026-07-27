using HRMS.Data.Entities;
namespace HRMS.Interfaces
{
    public interface IDepartmentService
    {
        Task<IEnumerable<Department>> GetAllDepartmentsAsync();
        Task AddDepartmentAsync(Department department);
        Task<Department> GetDepartmentByIdAsync(int id);
        Task UpdateDepartmentAsync(Department department);
        Task DeleteDepartmentAsync(int id);
        Task<bool> IsDepartmentNameExistsAsync(string departmentName);
        Task<int> GetNextDepartmentIdAsync();
    }
}