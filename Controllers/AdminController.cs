using HRMS.Data;
using HRMS.Enums;
using HRMS.Interfaces;
using HRMS.Models.Admin;
using HRMS.Models.Employee;
using HRMS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HRMS.Controllers
{
    [Authorize]
    public class AdminController : Controller
    {
        private readonly ICompanyService _companyService;
        private readonly IEmployeeService _employeeService;
        private readonly IDashboardService _dashboardService;
        private readonly IAuditLogService _auditService;
        private readonly AppDbContext _context;

        public AdminController(ICompanyService companyService, AppDbContext context, IEmployeeService employeeService, IDashboardService dashboardService, IAuditLogService auditService)
        {
            _companyService = companyService;
            _employeeService = employeeService;
            _dashboardService = dashboardService;
            _auditService = auditService;
            _context = context;
        }

        /// <summary>
        /// Fetches and displays data for the Admin Dashboard.
        /// </summary>
        /// <returns>The view for the Admin Dashboard.</returns>
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AdminDashboard()
        {
            var model = await _dashboardService.GetAdminDashboardDataAsync();
            return View(model);
        }

        public IActionResult Dashboard()
        {
            return View();
        }

        #region CompanyProfile
        /// <summary>
        /// Retrieves the official company profile details to display on the profile page.
        /// </summary>
        /// <returns>Returns the CompanyProfileViewModel, or a new empty ViewModel if no record exists.</returns>
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CompanyProfile()
        {
            var companyViewModel = await _companyService.GetCompanyProfileAsync();
            return View(companyViewModel ?? new CompanyProfileViewModel());
        }

        /// <summary>
        /// Updates the company profile details.
        /// </summary>
        /// <param name="model">The company profile data payload containing updated details.</param>
        /// <returns>An OK status with a success message, or an error status if the update fails.</returns>

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateCompanyProfile([FromBody] CompanyProfileViewModel model)
        {
            if (model == null)
            {
                return BadRequest(new { message = "Data is null" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }
            var adminAccountId = User.FindFirst("AccountId")?.Value;
            int currentAccountId = int.Parse(adminAccountId ?? "1");
            var result = await _companyService.UpdateCompanyProfileAsync(model, currentAccountId);
            if (!result.Success)
            {
                if (result.Message.Contains("not found"))
                {
                    return NotFound(new { message = result.Message });
                }
                return StatusCode(500, result.Message);
            }

            return Ok(new { message = result.Message });
        }
        #endregion

        #region HRDirectory
        /// <summary>
        /// Retrieves and displays the list of HR accounts based on their active or resigned status.
        /// </summary>
        /// <param name="status">The account status filter, default is "Active".</param>
        /// <returns>The HR directory view populated with the HR accounts list.</returns>
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> HRDirectory(string status = "Active")
        {
            var hrList = await _employeeService.GetHRDirectoryListAsync(status);

            ViewBag.CurrentStatus = status;

            return View(hrList);
        }

        /// <summary>
        /// Registers a new HR account inside the system and generates an automated password.
        /// </summary>
        /// <param name="model">The registration data payload for the new HR account.</param>
        /// <returns>A 200 OK status on success, or a 400 BadRequest if registration fails.</returns>
        [HttpPost]
        public async Task<IActionResult> RegisterHRAccount([FromBody] UserRegisterViewModel model)
        {
            if (model == null)
            {
                return BadRequest(new { success = false, message = "Data is null" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, message = "Invalid data format" });
            }
            var adminIdClaim = User.FindFirst("AccountId")?.Value;
            int currentAdminId = int.Parse(adminIdClaim ?? "1");
            var result = await _employeeService.RegisterNewUserAccountAsync(model, currentAdminId);

            if (!result.Success)
            {
                return BadRequest(new { success = false, message = result.Message });
            }

            return Ok(new { success = true, message = result.Message });
        }

        /// <summary>
        /// Updates the employment status and resignation records of an HR account.
        /// </summary>
        /// <param name="model">The update data payload holding account status change details.</param>
        /// <returns>A 200 OK status on success, or an error status if the operation fails.</returns>
        [HttpPost]
        public async Task<IActionResult> UpdateHRStatus([FromBody] HRUpdateViewModel model)
        {
            if (model == null)
            {
                return BadRequest(new { success = false, message = "Data is null" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, message = "Invalid data format" });
            }

            var adminIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            int currentAdminId = int.Parse(adminIdClaim ?? "1");

            var isSaved = await _employeeService.UpdateHRStatusAsync(model, currentAdminId);

            if (!isSaved)
            {
                return StatusCode(500, new { success = false, message = "Something went wrong while updating HR status." });
            }

            return Ok(new { success = true, message = "HR account status updated successfully!" });
        }
        #endregion

        #region EmployeeDirectory
        /// <summary>
        /// Retrieves for available departments and positions required for employee registration.
        /// </summary>
        /// <returns>A JSON object containing the list of department profiles and position titles.</returns
        [HttpGet]
        public async Task<IActionResult> GetRegistrationData(int roleId)
        {
            var departments = await _employeeService.GetAllDepartmentsAsync();
            var positions = Enum.GetNames(typeof(HRMS.Enums.Position.Position));

            if (roleId == 2)
            {
                positions = positions.Where(p => p == "HR").ToArray();
                departments = departments.Where(d => d.DepartmentName == "HR").ToArray();
            }
            else
            {
                positions = positions.Where(p => p != "HR").ToArray();
                departments = departments.Where(d => d.DepartmentName != "HR").ToArray();
            }

            return Json(new
            {
                departments = departments.Select(d => new { id = d.DepartmentId, name = d.DepartmentName }),
                positions
            });
        }
        /// <summary>
        /// Registers a new regular Employee account and explicitly assigns Role_Id = Employee(3).
        /// </summary>
        /// <param name="model">The registration data payload for the new employee account.</param>
        /// <returns>A 200 OK status on success, or a 400 BadRequest if registration fails.</returns>
        [HttpPost]
        [Authorize(Roles = "HR")]
        public async Task<IActionResult> RegisterEmployeeAccount([FromBody] UserRegisterViewModel model)
        {
            if (model == null)
            {
                return BadRequest(new { success = false, message = "Data is null" });
            }

            model.Role_Id = (int)UserRole.Employee;

            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, message = "Invalid data format" });
            }

            var accountIdClaim = User.FindFirst("AccountId")?.Value;
            int currentAdminId = int.Parse(accountIdClaim ?? "1");
            var result = await _employeeService.RegisterNewUserAccountAsync(model, currentAdminId);

            if (!result.Success)
            {
                return BadRequest(new { success = false, message = result.Message });
            }

            return Ok(new { success = true, message = result.Message });
        }

        /// <summary>
        /// Fetches existing data for a specific user to display inside the Edit Profile Popup modal.
        /// </summary>
        /// <param name="userId">The unique identifier of the target employee/HR.</param>
        /// <param name="isHRDirectory">Flag to track if the request comes from the HR Directory UI page.</param>
        /// <param name="isMyTeam">Flag to track if the request comes from the Team management UI page.</param>
        /// <returns>A partial view containing the profile update form fields pre-filled with data.</returns>
        [HttpGet]
        public async Task<IActionResult> GetEditProfilePopup(int userId, bool isHRDirectory = false, bool isMyTeam = false)
        {
            if (userId <= 0)
            {
                return BadRequest("Invalid User ID");
            }

            var employeeData = await _employeeService.GetHRForEditAsync(userId);
            if (employeeData == null)
            {
                return NotFound(new { message = "Employee not found." });
            }

            var allDepartments = await _employeeService.GetAllDepartmentsAsync();
            ViewBag.Departments = allDepartments.Where(d => !d.DepartmentName.Contains("HR", StringComparison.OrdinalIgnoreCase)).ToList();
            var positions = await _employeeService.GetAllPositionsAsync();
            ViewBag.Positions = positions ?? new List<string>();
            ViewData["IsHRDirectory"] = isHRDirectory;
            ViewData["IsMyTeam"] = isMyTeam;

            return PartialView("/Views/Employee/EditProfilePopup.cshtml", employeeData);
        }

        /// <summary>
        /// Processes employee department head updates or resignation states submitted by an HR manager.
        /// </summary>
        /// <param name="model">The view model containing updated account status, and department assignments.</param>
        /// <returns>A JSON object indicating the message.</returns>
        [HttpPost]
        public async Task<IActionResult> UpdateEmployee([FromBody] HRUpdateViewModel model)
        {
            if (model == null || model.User_Id == 0)
            {
                return Json(new { success = false, message = "Invalid data provided." });
            }

            try
            {
                var accountId =
      User.FindFirstValue("AccountId");

                int currentAccountId =
                    int.TryParse(accountId, out var id) ? id : 0;

                bool success = false;

                if (model.AccountStatus == "Active")
                {
                    success = await _employeeService.UpdateEmployeeAsync(
         model,
         currentAccountId);
                }
                else
                {
                    success = await _employeeService.UpdateHRStatusAsync(
        model,
        currentAccountId);
                }

                if (success)
                {
                    return Json(new { success = true, message = "Employee profile updated successfully." });
                }

                return Json(new { success = false, message = "Update failed. Please try again." });
            }
            catch (Exception ex)
            {
                var message = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Json(new { success = false, message = "Database Error: " + message });
            }
        }

        #endregion

        #region Audit Log
        /// <summary>
        /// Retrieves audit log records and applies optional filtering
        /// based on role, day, and month criteria.
        /// </summary>
        /// <param name="roleId">Optional role identifier.</param>
        /// <param name="day">Optional day filter.</param>
        /// <param name="month">Optional month filter.</param>
        /// <returns>
        /// Returns the Audit Log view with filtered audit log records.
        /// </returns>
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AuditLog(int? roleId, int? day, int? month)
        {
            var roles = await _context.Roles.ToListAsync();
            ViewBag.Roles = roles;
            var adminRole = roles.FirstOrDefault(r => r.Role_Name.Equals("Admin", StringComparison.OrdinalIgnoreCase));
            int adminRoleId = adminRole != null ? adminRole.Role_Id : 1;
            if (!roleId.HasValue && !day.HasValue && !month.HasValue)
            {
                roleId = adminRoleId;
                day = DateTime.Now.Day;
                month = DateTime.Now.Month;
            }
            ViewBag.SelectedRoleId = roleId;
            ViewBag.SelectedDay = day;
            ViewBag.SelectedMonth = month;
            var logs = await _auditService.GetFilteredLogsAsync(roleId, day, month);
            return View("AuditLog", logs ?? new List<HRMS.Data.Entities.AuditLog>());
        }
        #endregion
    }
}