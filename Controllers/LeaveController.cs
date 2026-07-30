using HRMS.Data;
using HRMS.Data.Entities;
using HRMS.Interfaces;
using HRMS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace HRMS.Controllers
{
    public class LeaveController : Controller
    {
        private readonly ILeaveService _leaveService;
        private readonly AppDbContext _context;
        private readonly IAuditLogService _auditLogService;
        public LeaveController(ILeaveService leaveService, AppDbContext context, IAuditLogService auditLogService)
        {
            _leaveService = leaveService;
            _context = context;
            _auditLogService = auditLogService;
        }

        #region Leave Policy
        /// <summary>
        /// Displays the leave policy setup page.
        /// </summary>
        /// <returns>Leave setup view with leave types and policies.</returns>
        public IActionResult LeaveSetup()
        {
            var viewModel = new LeaveSetupViewModel { LeavePolicies = _leaveService.GetAllPolicies(), LeaveTypes = _leaveService.GetAllLeaveTypes() };
            return View(viewModel);
        }

        /// <summary>
        /// Creates a new leave policy.
        /// </summary>
        /// <param name="model">Leave policy information.</param>
        /// <returns>JSON result indicating success or failure.</returns>
        [HttpPost]
        public async Task<IActionResult> CreateLeavePolicy(LeavePolicy model)
        {
            try
            {
                await _leaveService.CreatePolicy(model);
                var accountIdClaim = User.FindFirst("AccountId")?.Value;
                if (!string.IsNullOrEmpty(accountIdClaim))
                {
                    int performedAccountId = int.Parse(accountIdClaim);
                    await _auditLogService.AddLogAsync(performedAccountId, model, "LeaveSetup", "Created");
                }
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }
        #endregion

        #region Leave Request
        /// <summary>
        /// Submits a new leave request.
        /// Performs balance validation, policy validation,
        /// attachment validation, and updates leave balances.
        /// </summary>
        /// <param name="model">Leave request information.</param>
        /// <returns>JSON result indicating success or failure.</returns>
        [HttpPost]
        public async Task<IActionResult> Apply([FromForm] LeaveRequestViewModel model)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                return Json(new { success = false, message = "User not found." });
            }
            int uId = int.Parse(userIdClaim);
            var user = await _context.Users.FindAsync(uId);
            if (user != null)
            {
                DateTime today1 = DateTime.UtcNow.Date;
                DateTime hireDate = user.Hired_Date;
                int yearsSinceHire = today1.Year - hireDate.Year;
                DateTime cycleStartDate = hireDate.AddYears(yearsSinceHire);
                if (today1 < cycleStartDate)
                {
                    cycleStartDate = hireDate.AddYears(yearsSinceHire - 1);
                }
                DateTime cycleEndDate = cycleStartDate.AddYears(1);
                DateTime startDateRequested = DateTime.Parse(model.StartDate);
                if (startDateRequested.Date < cycleStartDate.Date || startDateRequested.Date >= cycleEndDate.Date)
                {
                    return Json(new { success = false, message = $"Leave is only allowed between {cycleStartDate:yyyy-MM-dd} and {cycleEndDate.AddDays(-1):yyyy-MM-dd}." });
                }
            }
            await _leaveService.EnsureLeaveBalanceExistsAsync(uId);
            var hasPendingRequest = await _context.LeaveRequests.AnyAsync(r => r.User_Id == uId && r.Leave_Type_Id == model.LeaveTypeId && r.status == "Pending");
            if (hasPendingRequest)
            {
                return Json(new { success = false, message = "You already have a pending request for this leave type." });
            }
            var startDate = DateTime.SpecifyKind(DateTime.Parse(model.StartDate).Date, DateTimeKind.Utc);
            var endDate = DateTime.SpecifyKind(DateTime.Parse(model.EndDate).Date, DateTimeKind.Utc);
            var isApprovedOverlap = await _context.LeaveRequests.AnyAsync(r => r.User_Id == uId && r.status.Trim() == "Approved" && (startDate <= r.end_date && endDate >= r.Start_Date));
            if (isApprovedOverlap)
            {
                return Json(new { success = false, message = " The selected dates overlap with an approved leave request." });
            }
            var isPendingOverlap = await _context.LeaveRequests.AnyAsync(r => r.User_Id == uId && r.status.Trim() == "Pending" && (startDate <= r.end_date && endDate >= r.Start_Date));
            if (isPendingOverlap)
            {
                return Json(new { success = false, message = " You already have a pending leave request for the selected dates." });
            }
            var leaveType = await _context.LeaveTypes.FindAsync(model.LeaveTypeId);
            if (leaveType == null)
            {
                return Json(new { success = false, message = "Invalid leave type." });
            }
            string leaveName = leaveType.Leave_Name.Trim().ToLower();
            string method = (leaveName == "medical" || leaveName == "maternity" || leaveName == "paternity") ? "Calendar" : "Working";



            model.TotalDays = await _leaveService.CalculateLeaveDaysAsync(startDate, endDate, method, startDate.Year);



            if (method == "Working" && model.TotalDays <= 0)
            {
                return Json(new
                {
                    success = false,
                    message = "Selected date range contains only weekends or company holidays. No leave request is needed."
                });
            }
            if (method == "Calendar")
            {
                int workingDaysCount = await _leaveService.CalculateLeaveDaysAsync(startDate, endDate, "Working", startDate.Year);
                if (workingDaysCount <= 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Selected date range contains only weekends or company holidays. No leave request is needed."
                    });
                }
            }

            var balance = await _context.LeaveBalances.Include(b => b.LeaveType).Where(b => b.User_Id == uId && b.Leave_Type_Id == model.LeaveTypeId).OrderByDescending(b => b.Year).FirstOrDefaultAsync();
            if (balance == null)
            {
                return Json(new { success = false, message = "Leave balance not found." });
            }
            if (balance.Remaining_Days <= 0)
            {
                return Json(new { success = false, message = "Insufficient leave balance. You have 0 days remaining." });
            }
            if (model.TotalDays > balance.Remaining_Days)
            {
                return Json(new { success = false, message = $"Insufficient leave balance. You have only {balance.Remaining_Days} days." });
            }
            DateTime today = DateTime.UtcNow.Date;
            DateTime start = DateTime.Parse(model.StartDate);
            if (start.Date < today)
            {
                return Json(new { success = false, message = "Invalid Start Date: You cannot select a date in the past." });
            }
            if (leaveType == null)
            {
                return Json(new { success = false, message = "Invalid leave type." });
            }
            var policy = await _context.LeavePolicies.FirstOrDefaultAsync(p => p.Leave_Type_Id == model.LeaveTypeId);
            if (policy != null && model.TotalDays > policy.Total_Days)
            {
                return Json(new { success = false, message = $"The requested duration exceeds the limit of {policy.Total_Days} days." });
            }
            bool isMedical = leaveType.Leave_Name.Trim().Equals("Medical", StringComparison.OrdinalIgnoreCase);
            if (isMedical && (model.Attachment == null || model.Attachment.Length == 0))
            {
                return Json(new { success = false, message = "A medical certificate is required for medical leave." });
            }
            string? uniqueFileName = null;
            if (model.Attachment != null && model.Attachment.Length > 0)
            {
                string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }
                uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(model.Attachment.FileName);
                string filePath = Path.Combine(uploadsFolder, uniqueFileName);
                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await model.Attachment.CopyToAsync(fileStream);
                }
            }
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    var request = new LeaveRequest { User_Id = uId, Leave_Type_Id = model.LeaveTypeId, Start_Date = startDate, end_date = endDate, total_days = model.TotalDays, reason = model.Reason, status = "Pending", created_at = DateTime.UtcNow, attachment = uniqueFileName };
                    _context.LeaveRequests.Add(request);
                    balance.Used_Days += model.TotalDays;
                    balance.Remaining_Days -= model.TotalDays;
                    balance.updated_at = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    var updatedBalance = await _context.LeaveBalances.FirstOrDefaultAsync(b => b.User_Id == uId && b.Leave_Type_Id == model.LeaveTypeId);
                    return Json(new { success = true, message = "Leave request submitted successfully.", newBalance = updatedBalance?.Remaining_Days });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    var innerException = ex.InnerException != null ? ex.InnerException.Message : "No Inner Exception";
                    return Json(new { success = false, message = "Error: " + ex.Message + " | Inner: " + innerException });
                }
            }
        }

        /// <summary>
        /// Updates an existing leave request and recalculates leave balances.
        /// </summary>
        /// <param name="model">Updated leave request information.</param>
        /// <returns>JSON result indicating success or failure.</returns>
        [HttpPost]
        public async Task<IActionResult> Update([FromForm] LeaveRequestViewModel model)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim)) return Json(new { success = false, message = "User not found." });
            int uId = int.Parse(userIdClaim);
            DateTime today = DateTime.UtcNow.Date;
            var user = await _context.Users.FindAsync(uId);
            if (user != null)
            {
                DateTime hireDate = user.Hired_Date;
                int yearsSinceHire = today.Year - hireDate.Year;
                DateTime cycleStartDate = hireDate.AddYears(yearsSinceHire);

                if (today < cycleStartDate)
                {
                    cycleStartDate = hireDate.AddYears(yearsSinceHire - 1);
                }
                DateTime cycleEndDate = cycleStartDate.AddYears(1);
                DateTime startDateRequested = DateTime.Parse(model.StartDate);
                if (startDateRequested.Date < cycleStartDate.Date || startDateRequested.Date >= cycleEndDate.Date)
                {
                    return Json(new { success = false, message = $"Leave is only allowed between {cycleStartDate:yyyy-MM-dd} and {cycleEndDate.AddDays(-1):yyyy-MM-dd}." });
                }
            }
            var existingLeaveTypeRequest = await _context.LeaveRequests.AnyAsync(r =>
                r.User_Id == uId &&
                r.Leave_Request_Id != model.LeaveRequestId &&
                r.Leave_Type_Id == model.LeaveTypeId &&
                r.status.Trim().ToLower() == "pending");

            if (existingLeaveTypeRequest)
            {
                return Json(new { success = false, message = "You already have a pending leave request for this leave type." });
            }

            DateTime startDate = DateTime.SpecifyKind(DateTime.Parse(model.StartDate).Date, DateTimeKind.Utc);
            DateTime endDate = DateTime.SpecifyKind(DateTime.Parse(model.EndDate).Date, DateTimeKind.Utc);
            if (startDate.Date < today)
            {
                return Json(new { success = false, message = "You cannot select a date in the past." });
            }
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    var request = await _context.LeaveRequests.FindAsync(model.LeaveRequestId);
                    if (request == null)
                    {
                        return Json(new { success = false, message = "Request not found." });
                    }
                    if (request.status.Trim().ToLower() == "approved")
                    {
                        return Json(new { success = false, message = "Approved leave cannot be modified." });
                    }
                    var isOverlap = await _context.LeaveRequests.AnyAsync(r => r.User_Id == request.User_Id && r.Leave_Request_Id != model.LeaveRequestId && (r.status.Trim().ToLower() == "pending" || r.status.Trim().ToLower() == "approved") && startDate <= r.end_date && endDate >= r.Start_Date);
                    if (isOverlap)
                    {
                        return Json(new { success = false, message = " The selected dates overlap with your existing leave request (Pending or Approved)." });
                    }
                    var leaveType = await _context.LeaveTypes.FindAsync(model.LeaveTypeId);
                    string method = (leaveType.Leave_Name.Trim().ToLower() == "medical" || leaveType.Leave_Name.Trim().ToLower() == "maternity" || leaveType.Leave_Name.Trim().ToLower() == "paternity") ? "Calendar" : "Working";
                    model.TotalDays = await _leaveService.CalculateLeaveDaysAsync(startDate, endDate, method, startDate.Year);
                    if (method == "Working" && model.TotalDays <= 0)
                    {
                        return Json(new
                        {
                            success = false,
                            message = "Selected date range contains only weekends or company holidays. No leave request is needed."
                        });
                    }
                    if (method == "Calendar")
                    {
                        int workingDaysCount = await _leaveService.CalculateLeaveDaysAsync(startDate, endDate, "Working", startDate.Year);

                        if (workingDaysCount <= 0)
                        {
                            return Json(new
                            {
                                success = false,
                                message = "Selected date range contains only weekends or company holidays. No leave request is needed."
                            });
                        }
                    }


                    var oldBalance = await _context.LeaveBalances.Where(b => b.User_Id == request.User_Id && b.Leave_Type_Id == request.Leave_Type_Id).OrderByDescending(b => b.Year).FirstOrDefaultAsync();
                    if (oldBalance != null)
                    {
                        oldBalance.Used_Days -= request.total_days;
                        oldBalance.Remaining_Days += request.total_days;
                    }
                    var newBalance = await _context.LeaveBalances.Where(b => b.User_Id == request.User_Id && b.Leave_Type_Id == model.LeaveTypeId).OrderByDescending(b => b.Year).FirstOrDefaultAsync();
                    if (newBalance == null || model.TotalDays > newBalance.Remaining_Days)
                    {
                        return Json(new { success = false, message = "Insufficient leave balance." });
                    }
                    newBalance.Used_Days += model.TotalDays;
                    newBalance.Remaining_Days -= model.TotalDays;
                    newBalance.updated_at = DateTime.UtcNow;
                    request.Leave_Type_Id = model.LeaveTypeId;
                    request.Start_Date = startDate;
                    request.end_date = endDate;
                    request.total_days = model.TotalDays;
                    request.reason = model.Reason;
                    request.updated_at = DateTime.UtcNow;
                    bool isMedical = leaveType.Leave_Name.Trim().ToLower() == "medical";
                    if (isMedical && model.Attachment != null)
                    {
                        string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");
                        string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(model.Attachment.FileName);
                        using (var fileStream = new FileStream(Path.Combine(uploadsFolder, uniqueFileName), FileMode.Create)) await model.Attachment.CopyToAsync(fileStream);
                        request.attachment = uniqueFileName;
                    }
                    else if (!isMedical)
                    {
                        request.attachment = null;
                    }
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Json(new { success = true, message = "Leave updated successfully." });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return Json(new { success = false, message = "Error: " + ex.Message });
                }
            }
        }
        /// <summary>
        /// Deletes a pending leave request and restores leave balance.
        /// </summary>
        /// <param name="id">Leave request identifier.</param>
        /// <returns>JSON result indicating success or failure.</returns>
        [HttpPost]
        public async Task<IActionResult> DeleteLeave(int id)
        {
            bool isDeleted = await _leaveService.DeleteLeaveRequestAsync(id);
            if (isDeleted)
            {
                return Json(new { success = true, message = "Deletion completed successfully." });
            }
            else
            {
                return Json(new { success = false, message = "\"Unable to delete. The leave request may have already been approved." });
            }
        }
        #endregion

        #region Leave History
        /// <summary>
        /// Displays leave history and leave balance summary for the current user.
        /// </summary>
        /// <returns>Leave history view.</returns>
        public async Task<IActionResult> LeaveHistory()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                return RedirectToAction("Login", "Account");
            }
            int uId = int.Parse(userIdClaim);
            await _leaveService.EnsureLeaveBalanceExistsAsync(uId);
            var model = await _leaveService.GetDashboardBalancesAsync(uId);
            ViewBag.SelectedMonth = DateTime.Now.Month;
            ViewBag.SelectedYear = DateTime.Now.Year;
            ViewBag.LeaveTypes = await _leaveService.GetAllLeaveTypesAsync();
            ViewBag.LeavePolicies = await _context.LeavePolicies.ToListAsync();
            var list = await _leaveService.GetLeaveHistoryAsync(uId);
            foreach (var item in list)
            {
                Console.WriteLine($"ID={item.LeaveRequestId}, Attachment={item.Attachment}");
            }
            ViewBag.HistoryList = list ?? new List<HRMS.Models.LeaveDashboardViewModel>();
            return View(model);
        }

        /// <summary>
        /// Retrieves paginated leave history based on selected month and year.
        /// </summary>
        /// <param name="month">Selected month.</param>
        /// <param name="year">Selected year.</param>
        /// <param name="page">Page number.</param>
        /// <returns>JSON data for leave history pagination.</returns>
        [HttpGet]
        public async Task<IActionResult> GetFilteredHistory(int month, int year, int page = 1)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("UserId")?.Value;
                if (string.IsNullOrEmpty(userIdClaim))
                {
                    return Json(new { success = false, message = "User not authenticated" });
                }
                int uId = int.Parse(userIdClaim);
                int pageSize = 10;
                var (list, totalCount) = _leaveService.GetLeaveHistory(uId, month, year, page, pageSize);
                var resultList = list ?? Enumerable.Empty<LeaveDashboardViewModel>();

                return Json(new { items = resultList, totalCount = totalCount, totalPages = (int)Math.Ceiling(totalCount / (double)pageSize), currentPage = page });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Retrieves all leave policies.
        /// </summary>
        /// <returns>JSON collection of leave policies.</returns>
        [HttpGet]
        public JsonResult GetLeavePolicies()
        {
            var policies = _leaveService.GetAllPolicies();
            return Json(policies);
        }
        #endregion

        #region Dashboard
        /// <summary>
        /// Displays dashboard information including leave balances.
        /// </summary>
        /// <returns>Dashboard view.</returns>
        public async Task<IActionResult> Dashboard()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                return RedirectToAction("Login", "Account");
            }
            int uId = int.Parse(userIdClaim);
            await _leaveService.EnsureLeaveBalanceExistsAsync(uId);
            var model = await _leaveService.GetDashboardBalancesAsync(uId);
            return View(model);
        }

        /// <summary>
        /// Displays the default leave page.
        /// </summary>
        /// <returns>Index view.</returns>
        public IActionResult Index()
        {
            ViewBag.SelectedMonth = DateTime.Now.Month.ToString();
            ViewBag.SelectedYear = DateTime.Now.Year.ToString();
            return View();
        }
        #endregion

        #region Anniversary Process
        /// <summary>
        /// Executes anniversary carry-forward processing for all eligible employees.
        /// </summary>
        /// <returns>JSON result indicating success or failure.</returns>
        [HttpPost]
        public async Task<IActionResult> RunAnniversaryProcess()
        {
            try
            {
                await _leaveService.ProcessAnniversaryCarryForward();
                return Json(new { success = true, message = "Anniversary process completed." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Updates leave balance by applying carried-forward leave days.
        /// </summary>
        /// <param name="userId">User identifier.</param>
        /// <param name="leaveTypeId">Leave type identifier.</param>
        public async Task UpdateBalanceWithCarryForward(int userId, int leaveTypeId)
        {
            var balance = await _context.LeaveBalances.FirstOrDefaultAsync(b => b.User_Id == userId && b.Leave_Type_Id == leaveTypeId);
            var policy = await _context.LeavePolicies.FirstOrDefaultAsync(p => p.Leave_Type_Id == leaveTypeId);
            if (balance != null && policy != null)
            {
                int carryForwardDays = balance.Carried_Forward_Days ?? 0;
                balance.Remaining_Days = policy.Total_Days + carryForwardDays;
                await _context.SaveChangesAsync();
            }
        }
        #endregion

        #region File Attachment
        /// <summary>
        /// Downloads a leave attachment file.
        /// </summary>
        /// <param name="fileName">Attachment file name.</param>
        /// <returns>Physical file download response.</returns>
        public IActionResult DownloadFile(string fileName)
        {
            var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads", fileName);
            if (!System.IO.File.Exists(path))
            {
                return NotFound();
            }
            return PhysicalFile(path, "application/octet-stream", fileName);
        }

        /// <summary>
        /// Downloads an attachment associated with a leave request.
        /// </summary>
        /// <param name="fileName">Attachment file name.</param>
        /// <returns>Physical file download response.</returns>
        [HttpGet]
        public IActionResult DownloadAttachment(string fileName)
        {
            string cleanFileName = fileName.Trim();
            string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            string path = Path.Combine(uploadsFolder, cleanFileName);
            if (!System.IO.File.Exists(path))
            {
                return NotFound("The file was not found on the server. The filename stored in the database might be incorrect.");
            }
            return PhysicalFile(path, "application/octet-stream", cleanFileName);
        }
        #endregion

        #region LeaveManagement

        /// <summary> Displays the main leave management dashboard.</summary>
        /// <returns>A view for leave management.</returns>
        public IActionResult LeaveManagement()
        {
            return View();
        }

        /// <summary>Renders the index view with filtered leave requests.</summary>
        /// <param name="mode">The filtering mode.</param>
        /// <param name="month">Optional month filter.</param>
        /// <param name="year">Optional year filter.</param>
        /// <param name="page">The current page number.</param>
        /// <returns>A view displaying the filtered list.</returns>
        public async Task<IActionResult> Index(string mode = "PendingRequests", int? month = null, int? year = null, int page = 1)
        {
            int pageSize = 1;
            int currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            bool isHR = User.IsInRole("HR");
            var (items, totalRecords, totalPages) = await _leaveService.GetFilteredLeavesAsync(mode, month, year, page, pageSize, currentUserId, isHR);
            ViewBag.SelectedMode = mode;
            ViewBag.SelectedMonth = month;
            ViewBag.SelectedYear = year;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalRecords = totalRecords;
            ViewBag.PageSize = pageSize;
            return View(items);
        }

        /// <summary>Fetches leave data as JSON for dynamic table updates.</summary>
        /// <param name="mode">The filtering mode.</param>
        /// <param name="month">Optional month filter.</param>
        /// <param name="year">Optional year filter.</param>
        /// <param name="employeeId">Optional employee filter.</param>
        /// <param name="page">The current page number.</param>
        /// <param name="pageSize">Number of records per page.</param>
        /// <returns>A JSON object containing the leave items and metadata.</returns>
        [HttpGet]
        public async Task<IActionResult> GetLeaveRequests(string mode, int? month, int? year, string? employeeId, int page = 1, int pageSize = 10)
        {
            int currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            bool isHR = User.IsInRole("HR");
            var (items, totalRecords, totalPages) = await _leaveService.GetFilteredLeavesAsync(
                mode, month, year, page, pageSize, currentUserId, isHR, employeeId);

            return Json(new
            {
                items = items,
                currentPage = page,
                totalRecords = totalRecords,
                totalPages = totalPages
            });
        }
        /// <summary>Updates the status of a leave request.</summary>
        /// <param name="model">The decision view model containing ID, status, and remarks.</param>
        /// <returns>A JSON object indicating success status.</returns>
        [HttpPost]
        public async Task<IActionResult> UpdateLeaveStatus([FromBody] Models.DecisionViewModel model)
        {
            int currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            bool isHR = User.IsInRole("HR");

            var performerAccount = await _context.UserAccounts
        .FirstOrDefaultAsync(a => a.User_Id == currentUserId);

            int performerAccountId = performerAccount != null
                ? performerAccount.Account_Id
                : currentUserId;

            bool result;

            if (model.Status.Equals("Rejected", StringComparison.OrdinalIgnoreCase))
            {
                result = await _leaveService.RejectLeaveRequestAsync(
                    model.LeaveRequestId,
                    model.Remark,
                    performerAccountId);   

            }
            else
            {
                result = await _leaveService.UpdateStatus(model, currentUserId, isHR);
            }

            return Json(new { success = result });
        }

        /// <summary>Exports leave history to an Excel file based on applied filters.</summary>
        /// <param name="mode">The view mode to export.</param>
        /// <param name="month">Optional month filter.</param>
        /// <param name="year">Optional year filter.</param>
        /// <returns>A downloadable Excel file.</returns>
        [HttpGet]
        public async Task<IActionResult> ExportLeaveToExcel(string mode, int? month, int? year)
        {
            int currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            bool isHR = User.IsInRole("HR");
            var (items, _, _) = await _leaveService.GetFilteredLeavesAsync(mode, month, year, page: 1, pageSize: int.MaxValue, currentUserId, isHR);

            var data = items.ToList();

            byte[] fileContents = _leaveService.ExportLeaveHistoryToExcel(data);

            string fileName = $"Leave_History_{DateTime.Now:yyyyMMdd}.xlsx";
            return File(
                fileContents,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName
            );
        }
        /// <summary>Retrieves a list of employees within the same department.</summary>
        /// <returns>A JSON list of employee IDs and names.</returns>
        [HttpGet]
        public IActionResult GetEmployees()
        {
            var currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            var currentUser = _context.Users.FirstOrDefault(u => u.User_Id == currentUserId);

            if (currentUser == null) return NotFound();
            var employees = _context.Users
                .Where(u => u.Dept_Id == currentUser.Dept_Id
                         && u.User_Id != currentUserId
                         && u.Position != "HR"
                         && u.User_Name != "HR"
                         && u.User_Name != "System Admin")
                .Select(u => new {
                    id = u.User_Id,
                    name = u.User_Name
                })
                .ToList();

            return Json(employees);
        }
        #endregion  LeaveManagement
    }
}