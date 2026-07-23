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

            string trimmedName = currentUserName?.Trim().ToLower() ?? "";
            var pendingLeaveQuery = _context.LeaveRequests.Where(l => l.status == "Pending");

            if (!string.IsNullOrEmpty(departmentName))
            {
                pendingLeaveQuery = pendingLeaveQuery.Include(l => l.User)
                    .Where(l => l.User != null && l.User.Department != null && l.User.Department.DepartmentName == departmentName);
            }

            if (!string.IsNullOrEmpty(currentUserName))
            {
                pendingLeaveQuery = pendingLeaveQuery.Where(l => l.User != null && l.User.User_Name.Trim().ToLower() != trimmedName);
            }
            model.PendingLeaveCount = await pendingLeaveQuery.CountAsync();


            var memberQuery = _context.Users.Where(u => u.Is_Active);

            if (!string.IsNullOrEmpty(departmentName))
            {
                memberQuery = memberQuery.Where(u => u.Department != null && u.Department.DepartmentName == departmentName);
            }

        
            if (!string.IsNullOrEmpty(currentUserName))
            {
                memberQuery = memberQuery.Where(u => u.User_Name.Trim().ToLower() != trimmedName);
            }
            model.TeamMembersCount = await memberQuery.CountAsync();


            var todayUtc = DateTime.UtcNow.Date;
            var leaveQuery = _context.LeaveRequests
                .Where(l => l.status == "Approved" && todayUtc >= l.Start_Date && todayUtc <= l.end_date);

            if (!string.IsNullOrEmpty(departmentName))
            {
                leaveQuery = leaveQuery.Where(l => l.User != null && l.User.Department != null && l.User.Department.DepartmentName == departmentName);
            }

            if (!string.IsNullOrEmpty(currentUserName))
            {
                leaveQuery = leaveQuery.Include(l => l.User).Where(l => l.User != null && l.User.User_Name.Trim().ToLower() != trimmedName);
            }
            model.OnLeaveTodayCount = await leaveQuery.CountAsync();


            var query = _context.Users.Include(u => u.Department).OrderBy(u => u.User_Id).AsQueryable();

            if (!string.IsNullOrEmpty(departmentName))
            {
                query = query.Where(u => u.Department != null && u.Department.DepartmentName == departmentName);
            }

            if (!string.IsNullOrEmpty(currentUserName))
            {
                query = query.Where(u => u.User_Name.Trim().ToLower() != trimmedName);
            }

         
            if (model.SelectedStatus == "Leave")
            {
                var leaveUserIds = await _context.LeaveRequests
                    .Where(l => l.status == "Approved" && todayUtc >= l.Start_Date && todayUtc <= l.end_date)
                    .Select(l => l.User_Id)
                    .ToListAsync();

                query = query.Where(u => leaveUserIds.Contains(u.User_Id));
            }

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

            return model;
        }

    }
}
