using System;
using System.Collections.Generic;

namespace HRMS.Models
{
    public class AttendanceRecordViewModel
    {
        public string UserRole { get; set; } = string.Empty;
        public bool IsDepartmentHead { get; set; }
        public int SelectedMonth { get; set; } = DateTime.Now.Month;
        public string DisplayMonthName { get; set; } = DateTime.Now.ToString("MMMM");
        public int SelectedYear { get; set; } = DateTime.Now.Year;
        public string SelectedDept { get; set; } = "Select Department";
        public string SelectedEmployee { get; set; } = "Select Employee";

        public IEnumerable<HRMS.Data.Entities.Attendance> Attendances { get; set; } = new List<HRMS.Data.Entities.Attendance>();
        public List<string> Departments { get; set; } = new List<string>();
        public List<string> Employees { get; set; } = new List<string>();

        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }
        public int TotalRecords { get; set; }
        public int PageSize { get; set; } = 10;
    }


}
