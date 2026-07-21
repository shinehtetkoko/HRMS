using HRMS.Data;
using HRMS.Interfaces;
using HRMS.Models;
using HRMS.Models.Employee;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HRMS.Services
{
    /// <summary>
    /// Provides data retrieval operations and analytical processing logic for administrative team management dashboards.
    /// </summary>
    public class TeamService : ITeamService
    {
        private readonly AppDbContext _context;

        public TeamService(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Compiles total analytical counts and fetches a paginated subset of employee records based on active filters.
        /// </summary>
        /// <param name="status">The lifecycle filter status string used to segment records (e.g., "All", "Leave").</param>
        /// <param name="currentUserName">The active username identity tracking credential from the runtime session.</param>
        /// <param name="page">The current page active sequence layout configuration index.</param>
        /// <param name="departmentName">The context department name parameter utilized for organizational boundary restrictions.</param>
        /// <returns>A data dashboard view model mapped with total summary metrics and paginated records.</returns>
        public async Task<MyTeamViewModel> GetMyTeamDashboardAsync(string status, string? currentUserName, int page, string? departmentName = null)
        {
            int pageSize = 10;

            var model = new MyTeamViewModel
            {
                SelectedStatus = string.IsNullOrEmpty(status) ? "All" : status,
                CurrentPage = page,
                PageSize = pageSize
            };

            // 1. Fetch total count of pending leave requests requiring evaluation
            model.PendingLeaveCount = await _context.LeaveRequests.CountAsync(l => l.status == "Pending");

            // 2. Compute total team members count bounded strictly within the supervisor's department boundary
            var memberQuery = _context.Users.Where(u => u.Is_Active);

            // [Dynamic Filter] Automatically filter members to match the specific logged-in Department Head's department context
            if (!string.IsNullOrEmpty(departmentName))
            {
                memberQuery = memberQuery.Where(u => u.Department != null && u.Department.DepartmentName == departmentName);
            }

            // [Dynamic Filter] Exclude the active Department Head's own identity profile match from the total team counter metric
            if (!string.IsNullOrEmpty(currentUserName))
            {
                var trimmedName = currentUserName.Trim().ToLower();
                memberQuery = memberQuery.Where(u => u.User_Name.Trim().ToLower() != trimmedName);
            }
            model.TeamMembersCount = await memberQuery.CountAsync();

            // 3. Compute total employees actively away on approved leave matching the current date timeframe
            var todayUtc = DateTime.UtcNow.Date;
            var leaveQuery = _context.LeaveRequests
                .Where(l => l.status == "Approved" && todayUtc >= l.Start_Date && todayUtc <= l.end_date);

            // [Dynamic Filter] Exclude the active Department Head's profile instance from the active today leave metric count
            if (!string.IsNullOrEmpty(currentUserName))
            {
                var trimmedName = currentUserName.Trim().ToLower();
                leaveQuery = leaveQuery.Include(l => l.User).Where(l => l.User != null && l.User.User_Name.Trim().ToLower() != trimmedName);
            }

            if (!string.IsNullOrEmpty(departmentName))
            {
                leaveQuery = leaveQuery.Where(l => l.User != null && l.User.Department != null && l.User.Department.DepartmentName == departmentName);
            }
            model.OnLeaveTodayCount = await leaveQuery.CountAsync();

            // 4. Retrieve primary dataset collections loaded directly into the main overview data table list grid layout
            var query = _context.Users.Include(u => u.Department).OrderBy(u => u.User_Id).AsQueryable();

            // [Dynamic Filter] Enforce strict data segmentation restricting display metrics exclusively to peer department employees
            if (!string.IsNullOrEmpty(departmentName))
            {
                query = query.Where(u => u.Department != null && u.Department.DepartmentName == departmentName);
            }

            // [Dynamic Filter - Crucial Adjustment] 
            // Explicitly filter out and prevent the current Department Head identity (whoever is logged in) 
            // from inadvertently appearing inside the primary table list grid data layout blocks
            if (!string.IsNullOrEmpty(currentUserName))
            {
                var trimmedName = currentUserName.Trim().ToLower();
                query = query.Where(u => u.User_Name.Trim().ToLower() != trimmedName);
            }

            // Apply special status filter to isolate users with active leave assignments if targeted specifically
            if (model.SelectedStatus == "Leave")
            {
                var leaveUserIds = await _context.LeaveRequests
                    .Where(l => l.status == "Approved" && todayUtc >= l.Start_Date && todayUtc <= l.end_date)
                    .Select(l => l.User_Id)
                    .ToListAsync();

                query = query.Where(u => leaveUserIds.Contains(u.User_Id));
            }

            // 5. Build pagination metadata parameters and map structural data results back into the target view model fields
            int totalRecords = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);
            if (totalPages < 1) totalPages = 1;

            model.TotalRecords = totalRecords;
            model.TotalPages = totalPages;

            model.Employees = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new EmployeeDto
                {
                    EmployeeId = u.User_Id.ToString(),
                    EmployeeName = u.User_Name,
                    Department = u.Department != null ? u.Department.DepartmentName : "No Department"
                }).ToListAsync();

            // Optional original segment handling individual profile details expansion lookups
            if (!string.IsNullOrEmpty(currentUserName) && int.TryParse(currentUserName, out int empId))
            {
                var emp = await _context.Users
                    .FirstOrDefaultAsync(u => u.User_Id == empId);

                if (emp != null)
                {
                    model.SelectedEmployee = new HRUpdateViewModel
                    {
                        User_Id = emp.User_Id,
                        User_Name = emp.User_Name,
                        Position = emp.Position,
                        User_Ph_No = emp.User_Ph_No,
                        Address = emp.Address
                    };
                }
            }

            return model;
        }
    }
}
