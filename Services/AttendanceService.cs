using ClosedXML.Excel;
using HRMS.Data;
using HRMS.Data.Entities;
using HRMS.Interfaces;
using HRMS.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace HRMS.Services
{
    public class AttendanceService : IAttendanceService
    {
        private readonly AppDbContext _context;

        public AttendanceService(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Retrieves the current timestamp from the database server.
        /// </summary>
        /// <returns>The current database server date and time.</returns>
        private async Task<DateTime> GetDatabaseTimeAsync()
        {
            return await _context.Database
                .SqlQuery<DateTime>($"""
            SELECT (NOW() AT TIME ZONE 'Asia/Yangon') AT TIME ZONE 'UTC' AS "Value"
        """)
                .SingleAsync();
        }

        #region Attendance Processing Logic
        /// <summary>
        /// Processes the daily check-in operation, handles file upload for selfies, evaluates late criteria, and logs the attendance record.
        /// </summary>
        /// <param name="userId">The unique identifier of the employee logging in.</param>
        /// <param name="workLocation">The type of work location (e.g., Office, Field).</param>
        /// <param name="checkInMode">The mode of check-in (e.g., Standard, Remote).</param>
        /// <param name="locationDetails">Optional details of the location.</param>
        /// <param name="attachment">The optional image file attachment uploaded by the user.</param>
        /// <returns>A tuple indicating whether the check-in succeeded along with a corresponding response message.</returns> 
        public async Task<(bool Success, string Message)> ProcessCheckInAsync(
            int userId, string workLocation, string checkInMode, string? locationDetails, IFormFile? attachment)
        {
            try
            {
                var dbTime = await GetDatabaseTimeAsync();
                var today = dbTime.Date;

                var alreadyCheckedIn = await _context.Set<Attendance>()
                    .AnyAsync(a => a.User_Id == userId && a.Attendance_Date == today);

                if (alreadyCheckedIn)
                {
                    return (false, "You are already checked in for today!");
                }

                if (!string.IsNullOrWhiteSpace(locationDetails) && locationDetails.Length > 50)
                {
                    return (false, "Location details must be 50 characters or less.");
                }

                string? attachmentPath = null;
                if (attachment != null && attachment.Length > 0)
                {
                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(attachment.FileName);
                    var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");

                    if (!Directory.Exists(uploadDir))
                    {
                        Directory.CreateDirectory(uploadDir);
                    }

                    var path = Path.Combine(uploadDir, fileName);
                    await using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await attachment.CopyToAsync(stream);
                        await stream.FlushAsync();
                    }
                    attachmentPath = "/uploads/" + fileName;
                }

                string attendanceStatus = "Present";
                var company = await _context.Set<Company>().FirstOrDefaultAsync();
                
                if (company != null)
                {
                    var officeStart = company.Office_Start_Time;
                    var lateCutoff = officeStart.Add(TimeSpan.FromMinutes(15));
                    var dbTimeMyanmar = dbTime.AddHours(6.5);

                    if (dbTimeMyanmar.TimeOfDay > lateCutoff)
                    {
                        attendanceStatus = "Late";
                    }
                }

                var attendanceLog = new Attendance
                {
                    User_Id = userId,
                    Attendance_Date = today,
                    Check_In = dbTime,
                    Attendance_Status = attendanceStatus,
                    Work_Location = workLocation,
                    Check_In_Mode = checkInMode,
                    Location_Detail = locationDetails,
                    Attachment = attachmentPath,
                    created_at = dbTime
                };

                _context.Set<Attendance>().Add(attendanceLog);
                await _context.SaveChangesAsync();

                return (true, "Daily check-in successful!");
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message);
            }
        }

        /// <summary>
        /// Processes the daily check-out operation by stamping the current timestamp onto the existing check-in record.
        /// </summary>
        /// <param name="userId">The unique identifier of the employee logging out.</param>
        /// <returns>A tuple indicating whether the check-out succeeded along with a corresponding response message.</returns>
        public async Task<(bool Success, string Message)> ProcessCheckOutAsync(int userId)
        {
            try
            {
                var dbTime = await GetDatabaseTimeAsync();
                var today = dbTime.Date;

                var attendanceRecord = await _context.Set<Attendance>()
                    .FirstOrDefaultAsync(a => a.User_Id == userId && a.Attendance_Date == today);

                if (attendanceRecord == null)
                {
                    return (false, "You haven't checked in for today yet!");
                }

                if (attendanceRecord.Check_Out != null)
                {
                    return (false, "You have already checked out for today!");
                }

                attendanceRecord.Check_Out = dbTime;

                _context.Set<Attendance>().Update(attendanceRecord);
                await _context.SaveChangesAsync();

                return (true, "Daily check-out successful!");
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error during check-out: " + ex.Message);
            }
        }
        #endregion

        #region Attendance Inquiry & Reporting
        /// <summary>
        /// Fetches the descriptive relational attendance query logs for a user, filtered by target months and years.
        /// </summary>
        /// <param name="userId">The target user account identifier to inspect.</param>
        /// <param name="month">The exact month filter digit metrics.</param>
        /// <param name="year">The exact year filter digits context criteria.</param>
        /// <returns>A descending chronological order collection list of attendance records populated with user and department contexts.</returns>
        public async Task<List<Attendance>> GetAttendanceHistoryAsync(int userId, int month, int year)
        {
            return await _context.Set<Attendance>()
                .Include(a => a.User)
                    .ThenInclude(u => u.Department)
                .Where(a => a.User_Id == userId &&
                            a.Attendance_Date.Month == month &&
                            a.Attendance_Date.Year == year)
                .OrderByDescending(a => a.Attendance_Date)
                .ToListAsync();
        }
        #endregion

        #region Attendance Record

        /// <summary>
        /// Retrieves filtered, role-based, and paginated attendance records along with department and employee lists for lookup dropdowns.
        /// HR can view all employees including DeptHeads. DeptHead cannot view their own records, only their department's employees.
        /// </summary>
        public async Task<AttendanceRecordViewModel> GetAttendanceRecordsAsync(int? month, int? year, string? dept, string? employee, int page, int pageSize, string userRole, string userDeptName, string currentUsername, bool isDeptHead)
        {
            int searchMonth = month ?? DateTime.Now.Month;
            int searchYear = year ?? DateTime.Now.Year;

            string[] monthNames = { "", "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
            string monthText = (searchMonth >= 1 && searchMonth <= 12) ? monthNames[searchMonth] : DateTime.Now.ToString("MMMM");

            var query = _context.Set<Attendance>()
                .Include(a => a.User)
                .ThenInclude(u => u.Department)
                .AsQueryable();

            query = query.Where(a => a.Attendance_Date.Month == searchMonth && a.Attendance_Date.Year == searchYear);

            if (userRole == "DeptHead")
            {

                if (!string.IsNullOrEmpty(userDeptName))
                {
                    query = query.Where(a => a.User != null && a.User.Department != null && a.User.Department.DepartmentName == userDeptName);
                }

                if (!string.IsNullOrEmpty(currentUsername))
                {
                    string lowerUsername = currentUsername.ToLower();
                    query = query.Where(a => a.User != null && a.User.User_Name.ToLower() != lowerUsername);
                }

                dept = userDeptName;
            }
            else if (userRole == "HR")
            {
                if (!string.IsNullOrEmpty(dept) && dept != "Select Department")
                {
                    query = query.Where(a => a.User != null && a.User.Department != null && a.User.Department.DepartmentName == dept);
                }
            }
            else
            {
                if (!string.IsNullOrEmpty(dept) && dept != "Select Department")
                {
                    query = query.Where(a => a.User != null && a.User.Department != null && a.User.Department.DepartmentName == dept);
                }
            }

            if (!string.IsNullOrEmpty(employee) && employee != "Select Employee")
            {
                query = query.Where(a => a.User != null && a.User.User_Name == employee);
            }


            var allDepartments = await _context.Set<Department>()
            .Where(d => d.DepartmentName != "HR")
            .Select(d => d.DepartmentName)
            .Distinct()
           .OrderBy(d => d)
            .ToListAsync() ?? new List<string>();

            var allEmployeesQuery = _context.Set<User>().Include(u => u.Department).AsQueryable();

            if (userRole == "DeptHead")
            {
                if (!string.IsNullOrEmpty(userDeptName))
                {
                    allEmployeesQuery = allEmployeesQuery.Where(u => u.Department != null && u.Department.DepartmentName == userDeptName);
                }
                if (!string.IsNullOrEmpty(currentUsername))
                {
                    string lowerUsername = currentUsername.ToLower();
                    allEmployeesQuery = allEmployeesQuery.Where(u => u.User_Name.ToLower() != lowerUsername);
                }
            }
            else
            {
                if (!string.IsNullOrEmpty(dept) && dept != "Select Department")
                {
                    allEmployeesQuery = allEmployeesQuery.Where(u => u.Department != null && u.Department.DepartmentName == dept);
                }

            }


            var allEmployees = await allEmployeesQuery
                .Select(u => u.User_Name)
                .Distinct()
                .OrderBy(e => e)
                .ToListAsync() ?? new List<string>();


            if (!string.IsNullOrEmpty(employee) && employee != "Select Employee" && !allEmployees.Contains(employee))
            {
                if (userRole != "DeptHead" || string.IsNullOrEmpty(currentUsername) || employee.ToLower() != currentUsername.ToLower())
                {
                    allEmployees.Add(employee);
                    allEmployees = allEmployees.OrderBy(e => e).ToList();
                }
            }

            int totalRecords = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);
            if (totalPages < 1) totalPages = 1;

            var records = await query
                .OrderByDescending(a => a.Attendance_Date)
                .ToListAsync() ?? new List<Attendance>();

            return new AttendanceRecordViewModel
            {
                UserRole = userRole,
                IsDepartmentHead = isDeptHead,
                SelectedMonth = searchMonth,
                DisplayMonthName = monthText,
                SelectedYear = searchYear,
                SelectedDept = dept ?? "Select Department",
                SelectedEmployee = employee ?? "Select Employee",
                Attendances = records,
                Departments = allDepartments,
                Employees = allEmployees,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalRecords = totalRecords,
                PageSize = pageSize
            };
        }

        /// <summary>
        /// Compiles filtered attendance history datasets matching target criteria and serializes the collections into a binary Excel file byte array stream.
        /// </summary>
        /// <param name="month">Optional target selection month indicator parameter filter.</param>
        /// <param name="year">Optional target selection year indicator parameter filter.</param>
        /// <param name="dept">Optional departmental classification sequence filter parameter.</param>
        /// <param name="employee">Optional explicit employee username string parameter identity filter.</param>
        /// <param name="userRole">The operational authorization role group assigned to the current runtime session context.</param>
        /// <param name="userDeptName">The specific functional business department tracking name assigned to the calling user context.</param>
        /// <param name="currentUsername">The unique operational account identity tag string tracking the running session identity.</param>
        /// <returns>A binary byte array block representing the formatted OpenXML spreadsheet contents ready for file downloads.</returns>
        public async Task<byte[]> ExportAttendanceRecordsAsync(int? month, int? year, string? dept, string? employee, string userRole, string userDeptName, string currentUsername)
        {

            int searchMonth = (month.HasValue && month.Value > 0) ? month.Value : DateTime.UtcNow.Month;
            int searchYear = (year.HasValue && year.Value > 0) ? year.Value : DateTime.UtcNow.Year;

            var query = _context.Set<Attendance>()
                .Include(a => a.User)
                .ThenInclude(u => u!.Department)
                .AsQueryable();


            query = query.Where(a => a.Attendance_Date.Month == searchMonth && a.Attendance_Date.Year == searchYear);

            if (userRole == "DeptHead")
            {
                query = query.Where(a => a.User != null && a.User.Department != null && a.User.Department.DepartmentName == userDeptName);

                if (!string.IsNullOrEmpty(currentUsername))
                {
                    query = query.Where(a => a.User != null && a.User.User_Name.ToLower() != currentUsername.ToLower());
                }
            }
            else
            {
                if (!string.IsNullOrEmpty(dept) && dept != "Select Department")
                {
                    query = query.Where(a => a.User != null && a.User.Department != null && a.User.Department.DepartmentName == dept);
                }
            }

            if (!string.IsNullOrEmpty(employee) && employee != "Select Employee")
            {
                query = query.Where(a => a.User != null && a.User.User_Name == employee);
            }

            var records = await query.OrderByDescending(a => a.Attendance_Date).ToListAsync();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Attendance Records");


                worksheet.Cell(1, 1).Value = "Employee ID";
                worksheet.Cell(1, 2).Value = "Employee Name";
                worksheet.Cell(1, 3).Value = "Department";
                worksheet.Cell(1, 4).Value = "Date";
                worksheet.Cell(1, 5).Value = "Check-in";
                worksheet.Cell(1, 6).Value = "Check-out";
                worksheet.Cell(1, 7).Value = "Status";
                worksheet.Cell(1, 8).Value = "Total Work Hours";

                var headerRange = worksheet.Range("A1:H1");
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#4F81BD");
                headerRange.Style.Font.FontColor = XLColor.White;

                int row = 2;
                foreach (var item in records)
                {
                    var userName = item.User?.User_Name ?? "-";
                    var deptName = item.User?.Department?.DepartmentName ?? "-";
                    var dateStr = item.Attendance_Date.ToString("dd MMM yyyy");

                    var checkIn = item.Check_In.ToString("hh:mm tt");
                    var checkOut = item.Check_Out.HasValue ? item.Check_Out.Value.ToString("hh:mm tt") : "-";

                    var hours = "00h 00m";
                    if (item.total_work_hours.HasValue)
                    {

                        hours = $"{item.total_work_hours.Value} hrs";
                    }
                    else if (item.Check_Out.HasValue)
                    {
                        var duration = item.Check_Out.Value - item.Check_In;
                        hours = $"{duration.Hours}h {duration.Minutes:D2}m";
                    }

                    worksheet.Cell(row, 1).Value = "EMP" + item.User_Id.ToString("D3");
                    worksheet.Cell(row, 2).Value = userName;
                    worksheet.Cell(row, 3).Value = deptName;
                    worksheet.Cell(row, 4).Value = dateStr;
                    worksheet.Cell(row, 5).Value = checkIn;
                    worksheet.Cell(row, 6).Value = checkOut;
                    worksheet.Cell(row, 7).Value = item.Attendance_Status;
                    worksheet.Cell(row, 8).Value = hours;

                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return stream.ToArray();
                }
            }
        }

        #endregion
    }
}