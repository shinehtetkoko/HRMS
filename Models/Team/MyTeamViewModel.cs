using HRMS.Models.Employee;
using System;
using System.Collections.Generic;

namespace HRMS.Models
{
    public class MyTeamViewModel
    {
        public int PendingLeaveCount { get; set; }
        public int TeamMembersCount { get; set; }
        public int OnLeaveTodayCount { get; set; }
        public List<EmployeeDto> Employees { get; set; } = new List<EmployeeDto>();
        public string SelectedStatus { get; set; } = "All";
        public HRUpdateViewModel? SelectedEmployee { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }
        public int TotalRecords { get; set; }
        public int PageSize { get; set; } = 10;
    }

    public class EmployeeDto
    {
        public string EmployeeId { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
    }

}
