using HRMS.Data;
using HRMS.Data.Entities;
using HRMS.Interfaces;
using Microsoft.EntityFrameworkCore;
namespace HRMS.Services
{
    public class DepartmentService : IDepartmentService
    {
        private readonly AppDbContext _context;
        public DepartmentService(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Retrieves all departments from the database in increasing order of DepartmentId.
        /// </summary>
        public async Task<IEnumerable<Department>> GetAllDepartmentsAsync()
        {
            return await _context.Departments
                                 .OrderBy(d => d.DepartmentId)
                                 .ToListAsync();
        }

        /// <summary>
        /// Adds a new department with a creation timestamp.
        /// </summary>
        public async Task AddDepartmentAsync(Department department)
        {
            if (department == null)
            {
                throw new ArgumentNullException(nameof(department));
            }
            department.CreatedAt = DateTime.UtcNow;
            _context.Departments.Add(department);
            await _context.SaveChangesAsync();
        }

        /// <summary>
        /// Checks if a department name already exists.
        /// </summary>
        public async Task<bool> IsDepartmentNameExistsAsync(string name)
        {
            return await _context.Departments.AnyAsync(d => d.DepartmentName.ToLower() == name.ToLower());
        }

        /// <summary>
        /// Retrieves a department by ID.
        /// </summary>
        public async Task<Department> GetDepartmentByIdAsync(int id)
        {
            var dept = await _context.Departments.FindAsync(id);
            return dept ?? new Department();
        }
        /// <summary>
        /// Calculates and returns the next available unique identifier for a new department.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation, containing the next integer ID.</returns>
        public async Task<int> GetNextDepartmentIdAsync()
        {
            if (await _context.Departments.AnyAsync())
            {
                int maxId = await _context.Departments.MaxAsync(d => d.DepartmentId);
                return maxId + 1;
            }
            return 1;
        }

        /// <summary>
        /// Updates department details and enforces name uniqueness.
        /// </summary>
        /// <exception cref="KeyNotFoundException">Thrown if ID is invalid.</exception>
        /// <exception cref="InvalidOperationException">Thrown if name conflict occurs.</exception>
        public async Task UpdateDepartmentAsync(Department department)
        {
            var existingDept = await _context.Departments.FindAsync(department.DepartmentId);
            if (existingDept == null)
            {
                throw new KeyNotFoundException($"Department with ID {department.DepartmentId} not found.");
            }
            if (existingDept.DepartmentName.ToLower() != department.DepartmentName.ToLower())
            {
                bool exists = await _context.Departments.AnyAsync(d => d.DepartmentName == department.DepartmentName);
                if (exists)
                {
                    throw new InvalidOperationException("AlreadyExists");
                }
            }

            existingDept.DepartmentName = department.DepartmentName;
            existingDept.updated_at = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }


        /// <summary>
        /// Deletes a department
        /// </summary>
        /// <param name="id">Department ID</param>
        /// <returns>A task that represents the asynchronous deletion operation.</returns>
        public async Task DeleteDepartmentAsync(int id)
        {
            var dept = await _context.Departments.FindAsync(id);
            if (dept != null)
            {
                _context.Departments.Remove(dept);
                await _context.SaveChangesAsync();
            }
        }
    }
}