using HRMS.Models.Employee;
using HRMS.Interfaces;
using HRMS.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace HRMS.Controllers
{
    public class EmployeeController : Controller
    {
        private readonly IEmployeeService _employeeService;
        private readonly IDashboardService _dashboardService;
        private readonly IAuditLogService _auditLogService;

        public EmployeeController(IEmployeeService employeeService, IDashboardService dashboardService,
    IAuditLogService auditLogService)
        {
            _employeeService = employeeService;
            _dashboardService = dashboardService;
            _auditLogService = auditLogService;
        }
        public IActionResult Index()
        {
            return RedirectToAction("DailyCheckIn", "Attendance");
        }

        #region HRDashboard
        /// <summary>
        /// Fetches and displays data for the HR Dashboard.
        /// </summary>
        /// <returns>The view for the HR Dashboard.</returns>
        [HttpGet]
        [Authorize(Roles = "HR")]
        public async Task<IActionResult> HRDashboard()
        {
            var model = await _dashboardService.GetHRDashboardDataAsync();
            return View(model);
        }
        #endregion

        #region Profile
        /// <summary>
        /// Fetches and displays the logged-in employee's profile data
        /// </summary>
        /// <returns>The view for the Profile.</returns>
        [HttpGet]
        [Authorize(Roles = "Employee")]
        public async Task<IActionResult> Profile()
        {
            if (!TryGetLoggedInUserId(out int loggedInAccountId))
            {
                return RedirectToAction("Login", "Auth");
            }
            var model = await _employeeService.GetProfileDataAsync(loggedInAccountId);
            return View(model);
        }

        /// <summary>
        /// Submit profile update request
        /// </summary>
        /// <param name="request">The view model containing the employee's updated profile data.</param>
        /// <returns>Redirects to the Profile with success/err msg.</returns>
        [HttpPost]
        [Authorize(Roles = "Employee")]
        public async Task<IActionResult> SubmitProfileRequest(UpdateProfileRequestViewModel request)
        {
            if (!TryGetLoggedInUserId(out int loggedInUserId))
            {
                return RedirectToAction("Login", "Auth");
            }

            request.UserId = loggedInUserId;
            string? errorMessage = await _employeeService.SubmitProfileUpdateRequestAsync(request);

            if (errorMessage != null)
            {
                TempData["ErrorMessage"] = errorMessage;
                return RedirectToAction("Profile");
            }

            TempData["SuccessMessage"] = "Your update request has been submitted successfully.";
            return RedirectToAction("Profile");
        }
        #endregion

        private bool TryGetLoggedInUserId(out int accountId)
        {
            accountId = 0;
            var userIdClaim = User.FindFirst("AccountId")?.Value;
            return !string.IsNullOrWhiteSpace(userIdClaim) && int.TryParse(userIdClaim, out accountId);
        }

        #region EmployeeDirectory
        /// <summary>
        /// Employee Directory logic
        /// </summary>
        /// <param name="status">The employment status filter.</param>
        /// <param name="department">The department filter.</param>
        /// <param name="page">The current page number for pagination.</param>
        /// <returns>The view for the Employee Directory.</returns>
        [Route("Admin/EmployeeDirectory")]
        [HttpGet]
        [Authorize(Roles = "HR")]
        public async Task<IActionResult> EmployeeDirectory(string status = "Active", string department = "All", int page = 1)
        {
            int pageSize = 10;

            var pagedResult = await _employeeService.GetFilteredEmployeesAsync(status, department, page, pageSize);

            ViewBag.CurrentStatus = status;
            ViewBag.SelectedDept = department;
            ViewBag.TotalRecords = pagedResult.TotalRecords;
            ViewBag.CurrentPage = pagedResult.CurrentPage;
            ViewBag.TotalPages = pagedResult.TotalPages;

            ViewBag.Departments = await _employeeService.GetDepartmentNamesAsync();

            var myViewModel = new HRMS.Models.Employee.DirectoryViewModel
            {
                HRDirectoryList = new List<HRMS.Models.Admin.HRDirectoryViewModel>(),

                EmployeeDirectoryList = pagedResult.Items,

                PagedResult = pagedResult
            };

            return View(myViewModel);
        }

        /// <summary>
        /// Deactivates a user account and cancels associated pending requests.
        /// Prevents an authenticated user from deleting their own account.
        /// </summary>
        /// <param name="userId">The ID of the user account to delete.</param>
        /// <returns>A JSON response indicating success or failure.</returns>
        [HttpPost]
        [Route("Admin/DeleteUser")]
        [Route("Admin/DeleteEmployee")]
        [Authorize(Roles = "Admin,HR")]
        public async Task<IActionResult> DeleteUser(int userId)
        {
            var currentUserIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                    ?? User.FindFirst("User_Id")?.Value;
            int.TryParse(currentUserIdClaim, out int currentUserId);

            var (success, message) = await _employeeService.DeleteUserAsync(userId, currentUserId);
            if (success)
            {
                return Json(new { success = true, message = "Employee deleted successfully." });
            }

            return Json(new { success = false, message = "Failed to delete employee." });
        }

        /// <summary>
        /// Restores a previously deactivated user account to active status.
        /// </summary>
        /// <param name="userId">The ID of the user account to restore.</param>
        /// <returns>A JSON response indicating success or failure.</returns>
        [HttpPost]
        [Route("Admin/RestoreUser")]
        [Route("Admin/RestoreEmployee")]
        [Authorize(Roles = "Admin,HR")]
        public async Task<IActionResult> RestoreUser([FromForm] int userId)
        {
            bool success = await _employeeService.RestoreUserAsync(userId);
            if (success)
            {
                return Json(new { success = true, message = "Employee restored successfully." });
            }
            return Json(new { success = false, message = "Failed to restore employee." });
        }

        /// <summary>
        /// Get Filtered list of employees
        /// </summary>
        /// <param name="status">The employment status filter.</param>
        /// <param name="department">The department filter.</param>
        /// <param name="page">The current page number for pagination.</param>
        /// <returns>The partial view containing the filtered employees.</returns>
        [HttpGet]
        [Authorize(Roles = "HR")]
        public async Task<IActionResult> GetFilteredEmployees(string status = "Active", string department = "All", int page = 1)
        {
            int pageSize = 10;
            var pagedResult = await _employeeService.GetFilteredEmployeesAsync(status, department, page, pageSize);

            return PartialView("_EmployeeTablePartial", pagedResult);
        }

        /// <summary>
        /// Export employees data to excel file
        /// </summary>
        /// <param name="status">The employment status filter.</param>
        /// <param name="department">The department filter.</param>
        /// <returns>An Excel file containing the employees data.</returns>
        [HttpGet]
        [Authorize(Roles = "HR")]
        public async Task<IActionResult> ExportEmployeeToExcel(string status = "Active", string department = "All")
        {
            byte[] fileContents = await _employeeService.ExportEmployeesToExcelAsync(status, department);

            return File(
                fileContents,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Employee_Report_{DateTime.Now:yyyyMMdd}.xlsx"
            );
        }

        /// <summary>
        /// Downloads the Excel import template for employee bulk registration if the file physical asset exists.
        /// </summary>
        /// <returns>A physical file stream payload response containing the OpenXML spreadsheet workbook, or an HTTP 404 response.</returns>
        public IActionResult DownloadTemplate()
        {
            var filePath = _employeeService.GetTemplateFilePath();

            if (!System.IO.File.Exists(filePath))
            {
                return NotFound("Template file not found.");
            }

            var fileBytes = System.IO.File.ReadAllBytes(filePath);
            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Employee_Import_Template.xlsx");
        }

        /// <summary>
        /// Register employees with excel file
        /// </summary>
        /// <param name="file">The uploaded Excel file containing employee information.</param>
        /// <returns>A JSON object with msg.</returns>
        [HttpPost]
        [IgnoreAntiforgeryToken]
        [Authorize(Roles = "HR")]
        public async Task<IActionResult> Import(IFormFile file)
        {
            if (file == null || file.Length == 0) return Json(new { success = false, message = "File is empty" });

            var extension = Path.GetExtension(file.FileName).ToLower();
            if (extension != ".xlsx" && extension != ".xls")
            {
                return Json(new { success = false, message = "Invalid file type. Please upload an Excel file." });
            }

            try
            {
                var result = await _employeeService.ReadExcelAsync(file);

                bool isTemplateInvalid = result.Errors.Any(e => e.ErrorMessage.Contains("Invalid Template"));
                if (isTemplateInvalid)
                {
                    return Json(new { success = false, message = result.Errors.First().ErrorMessage });
                }

                bool isExceedError = result.Errors.Any(e => e.ErrorMessage.Contains("exceeds the maximum limit"));
                if (isExceedError)
                {
                    return Json(new { success = false, message = result.Errors.First().ErrorMessage });
                }

                var importResult = await _employeeService.ImportEmployeesFromExcel(result.ValidData);

                var allErrors = result.Errors.Concat(importResult.Errors).ToList();

                if (allErrors.Any())
                {
                    var stream = _employeeService.GenerateErrorExcel(allErrors);
                    return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"ErrorReport_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
                }

                return Json(new { success = true, message = "Import completed successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred: " + ex.Message });
            }
        }

        /// <summary>
        /// Approve profile update request.
        /// </summary>
        /// <param name="userId">The ID of the employee whose profile update is being approved.</param>
        /// <returns>Redirects to the Employee Directory.</returns>
        [HttpPost]
        [Route("Admin/ApproveProfileUpdate")]
        [Route("Employee/ApproveProfileUpdate")]
        [Authorize(Roles = "Admin,HR")]
        public async Task<IActionResult> ApproveProfileUpdate(int userId, string fieldType)
        {
            var accountIdClaim = User.FindFirst("AccountId")?.Value;

            if (string.IsNullOrEmpty(accountIdClaim) ||
                !int.TryParse(accountIdClaim, out int reviewerAccountId))
            {
                return RedirectToAction("Login", "Auth");
            }

            var success = await _employeeService.ApproveProfileUpdateAsync(
                userId,
                fieldType,
                reviewerAccountId);
            return RedirectToAction("EmployeeDirectory");
        }

        [HttpPost]
        [Route("Admin/RejectFieldUpdate")]
        [Route("Employee/RejectFieldUpdate")]
        [Authorize(Roles = "Admin,HR")]
        public async Task<IActionResult> RejectFieldUpdate(int userId, string fieldType)
        {
            var accountIdClaim = User.FindFirst("AccountId")?.Value;
            if (string.IsNullOrEmpty(accountIdClaim) || !int.TryParse(accountIdClaim, out int reviewerAccountId))
            {
                return RedirectToAction("Login", "Auth");
            }

            await _employeeService.RejectFieldUpdateAsync(userId, fieldType, reviewerAccountId);
            return Ok();
        }
        #endregion

    }
}