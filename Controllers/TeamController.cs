using HRMS.Data;
using HRMS.Interfaces;
using HRMS.Models;
using HRMS.Models.Employee;
using HRMS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;

namespace HRMS.Controllers
{
    /// <summary>
    /// Manages organizational team structures, profile retrievals, and administrative employee data updates.
    /// </summary>
    public class TeamController : Controller
    {
        private readonly ITeamService _teamService;
        private readonly AppDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="TeamController"/> class with tracking context dependencies.
        /// </summary>
        /// <param name="teamService">The service layer handle utilized for team structural operations.</param>
        /// <param name="context">The database context instance used for data query executions.</param>
        public TeamController(ITeamService teamService, AppDbContext context)
        {
            _teamService = teamService;
            _context = context;
        }

        /// <summary>
        /// Dynamically retrieves and renders the team tracking dashboard records based on specified status matrices.
        /// </summary>
        /// <param name="status">The structural employee lifecycle status criteria used for segmentation, defaulting to "All".</param>
        /// <param name="page">The explicit active page segment index configuration utilized for pagination, defaulting to 1.</param>
        /// <returns>A web view containing the team dashboard data collection constraints.</returns>
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> MyTeam(string status = "All", int page = 1)
        {
          
            var currentUserName = User.Identity?.Name;
            string userDepartment = null;

            if (!string.IsNullOrEmpty(currentUserName))
            {
               
                var currentUser = await _context.Users
                    .Include(u => u.Department)
                    .FirstOrDefaultAsync(u => u.User_Name.Trim().ToLower() == currentUserName.Trim().ToLower());

                if (currentUser != null && currentUser.Department != null)
                {
                    userDepartment = currentUser.Department.DepartmentName;
                }
            }

            var model = await _teamService.GetMyTeamDashboardAsync(status, currentUserName, page, userDepartment);
            return View(model);
        }

        /// <summary>
        /// Fetches extensive database metrics for a single employee identity and maps fields into a modal partial view.
        /// </summary>
        /// <param name="id">The raw alphanumeric employee sequence string key expected for processing.</param>
        /// <returns>A partial html snippet representation view populated with structural profile details, or content alerts.</returns>
        [HttpGet]
        public async Task<IActionResult> GetEmployeeDetails(string id)
        {
            if (string.IsNullOrEmpty(id)) return Content("ID missing");
            string cleanId = id.Replace("EMP_", "").Trim();

            if (int.TryParse(cleanId, out int empId))
            {
                var emp = await _context.Users
                    .Include(u => u.Department)
                    .FirstOrDefaultAsync(u => u.User_Id == empId);

                if (emp != null)
                {
                    var account = await _context.UserAccounts.FirstOrDefaultAsync(a => a.User_Id == emp.User_Id);

                    var dto = new HRUpdateViewModel
                    {
                        User_Id = emp.User_Id,
                        User_Name = emp.User_Name,
                        Gender = emp.Gender,
                        Dob = emp.Dob,
                        Nrc = emp.Nrc,
                        Married_Status = emp.Married_Status,
                        Position = emp.Position,
                        DepartmentName = emp.Department != null ? emp.Department.DepartmentName : "No Department",
                        Hired_Date = emp.Hired_Date,
                        Qualification = emp.Qualification,
                        User_Ph_No = emp.User_Ph_No,
                        Email = account != null ? account.Email : "No Email",
                        Address = emp.Address
                    };

                    ViewData["IsMyTeam"] = true;
                    return PartialView("~/Views/Employee/EditProfilePopup.cshtml", dto);
                }
            }
            return Content("Employee not found");
        }
    }
}
