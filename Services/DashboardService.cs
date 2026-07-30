using HRMS.Data;
using HRMS.Models;
using HRMS.Models.Admin;
using HRMS.Models.Employee;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HRMS.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly AppDbContext _context;
        private readonly HealthCheckService _healthCheckService;

        public DashboardService(AppDbContext context, HealthCheckService healthCheckService)
        {
            _context = context;
            _healthCheckService = healthCheckService;
        }

        /// <summary>
        /// Display count of total departments, registered HRs, and active employees in the system.
        /// </summary>
        /// <returns>The view containing registered HR users.</returns>
        public async Task<AdminDashboardViewModel> GetAdminDashboardDataAsync()
        {
            var viewModel = new AdminDashboardViewModel();
            viewModel.TotalDepartments = await _context.Departments.CountAsync();
            viewModel.ActiveEmployees = await _context.Users
                .CountAsync(e => e.Is_Active
                              && !_context.Resignations.Any(r => r.User_Id == e.User_Id));

            var hrUsers = await _context.UserAccounts
                .Include(u => u.User)
                .ThenInclude(u => u.Department)
                .Where(u => u.Role_Id == 2 && u.User != null && u.User.Is_Active)
                .ToListAsync();

            viewModel.RegisteredHRsCount = hrUsers.Count;

            viewModel.RegisteredHRs = hrUsers.Select(h => new HRUserViewModel
            {
                HRId = $"HR{h.User_Id:D3}",
                HRName = h.User != null ? h.User.User_Name : "Unknown",
                DepartmentName = (h.User != null && h.User.Department != null) ? h.User.Department.DepartmentName : "N/A",
                Email = h.Email ?? "hr@hrsystem.com",
                Is_Active = h.User != null ? h.User.Is_Active : false
            }).ToList();

            return viewModel;
        }

        /// <summary>
        /// Display count of total employees, dpeartments, and daily leaves and pending actions.
        /// </summary>
        /// <returns>The view containing summary statistics.</returns>
        public async Task<HRDashboardViewModel> GetHRDashboardDataAsync()
        {
            var today = DateTime.UtcNow.Date;

            int totalEmployees = await _context.UserAccounts
                .CountAsync(ua => ua.Role_Id == 3
                               && ua.User != null
                               && ua.User.Is_Active
                               && !_context.Resignations.Any(r => r.User_Id == ua.User_Id));
            int totalDepartments = await _context.Departments.CountAsync();

            int onLeaveToday = await _context.LeaveRequests
                .CountAsync(l => l.status == "Approved" && today >= l.Start_Date.Date && today <= l.end_date.Date && l.User != null && l.User.Is_Active);

            int pendingLeaves = await _context.LeaveRequests.CountAsync(l => l.status == "Pending" && l.User != null && l.User.Is_Active);
            int pendingProfiles = await _context.ProfileUpdateRequests.CountAsync(p => p.Status == "Pending" && p.User != null && p.User.Is_Active);

            return new HRDashboardViewModel
            {
                TotalEmployees = totalEmployees,
                TotalDepartments = totalDepartments,
                TotalOnLeaveToday = onLeaveToday,
                PendingLeaveRequests = pendingLeaves,
                PendingProfileRequests = pendingProfiles,
                TotalPendingActions = pendingLeaves + pendingProfiles,
            };
        }

    }
}