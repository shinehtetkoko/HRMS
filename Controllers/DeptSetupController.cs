using HRMS.Data.Entities;
using HRMS.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
public class DeptSetupController : Controller
{
    private readonly IDepartmentService _departmentService;
    private readonly IAuditLogService _auditLogService;
    /// <summary>
    ///Initializes DeptSetupController
    /// </summary>
    /// <param name="departmentService">Department service instance</param>
    public DeptSetupController(IDepartmentService departmentService, IAuditLogService auditLogService)
    {
        _departmentService = departmentService;
        _auditLogService = auditLogService;
    }

    /// <summary>
    /// Loads the department setup page
    /// </summary>
    /// <returns>List of departments</returns>
    public async Task<IActionResult> DeptSetup()
    {
        var depts = await _departmentService.GetAllDepartmentsAsync();

        int nextId = await _departmentService.GetNextDepartmentIdAsync();

        ViewBag.NextDeptId = "DEPT-" + nextId.ToString("D3");

        var sortedDepts = depts.OrderBy(d => d.DepartmentId).ToList();
        return View(sortedDepts);
    }
    /// <summary>
    /// Generates and returns the next available Department ID in a formatted string (e.g., "DEPT-001") as JSON.
    /// </summary>
    /// <returns>
    /// A JSON object containing the formatted department ID.
    /// </returns>
    [HttpGet]
    public async Task<IActionResult> GetNextId()
    {
        int nextId = await _departmentService.GetNextDepartmentIdAsync();
        string formattedId = "DEPT-" + nextId.ToString("D3");
        return Json(new { nextId = formattedId });
    }
    /// <summary>
    /// Creates a new department based on the provided data.
    /// </summary>
    /// <param name="department">The department entity to create.</param>
    /// <returns>A JSON response indicating success or failure.</returns>
    [HttpPost]
    public async Task<IActionResult> CreateDepartment([FromBody] Department department)
    {
        if (string.IsNullOrWhiteSpace(department.DepartmentName))
        {
            return Json(new { success = false, message = "Please enter a department name." });
        }

        try
        {
            bool exists = await _departmentService.IsDepartmentNameExistsAsync(department.DepartmentName);
            if (exists)
            {
                return Json(new { success = false, message = "Department Name already exists." });
            }

            int nextId = await _departmentService.GetNextDepartmentIdAsync();
            department.DepartmentId = nextId;

            await _departmentService.AddDepartmentAsync(department);

            int performedById = int.Parse(User.FindFirst("AccountId")!.Value);
            await _auditLogService.AddLogAsync(performedById, department, "Department", "Created");

            return Json(new { success = true, message = "Data saved successfully." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = "Error saving data: " + ex.Message });
        }
    }
    /// <summary>
    /// Loads the edit view for a department
    /// </summary>
    /// <param name="department">Department entity</param>
    /// <returns>JSON result</returns>
    public async Task<IActionResult> Edit(int id)
    {
        var dept = await _departmentService.GetDepartmentByIdAsync(id);
        if (dept == null)
        {
            return NotFound();
        }
        return View(dept);
    }
    /// <summary>
    /// Updates an existing department's information.
    /// </summary>
    /// <param name="department">The updated department entity.</param>
    /// <returns>A JSON response with the update status and the timestamp.</returns>
    [HttpPost]
    public async Task<IActionResult> Edit([FromBody] Department department)
    {
        if (department.DepartmentName.Length > 50)
        {
            return Json(new { success = false, message = "Department name cannot exceed 50 characters." });
        }
        try
        {
            await _departmentService.UpdateDepartmentAsync(department);
            int performedById = int.Parse(User.FindFirst("AccountId")!.Value);
            await _auditLogService.AddLogAsync(performedById, department, "Department", "Updated");
            return Json(new { success = true, message = "Updated successfully.", updatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd") });
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message == "AlreadyExists")
            {
                return Json(new { success = false, message = "Department Name already exists." });
            }
            return Json(new { success = false, message = ex.Message });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = "Error: " + ex.Message });
        }
    }
    /// <summary>
    /// Deletes a department by its unique identifier.
    /// </summary>
    /// <param name="id">The ID of the department to be deleted.</param>
    /// <returns>
    /// A JSON result containing a success status and a descriptive message. 
    /// If the department is linked to users, returns a specific warning message.
    /// </returns>
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var department = await _departmentService.GetDepartmentByIdAsync(id);
        if (department == null)
        {
            return NotFound();
        }
        try
        {
            await _departmentService.DeleteDepartmentAsync(id);
            int performedById = int.Parse(User.FindFirst("AccountId")!.Value);
            await _auditLogService.AddLogAsync(performedById, department, "Department", "Deleted");
            return Json(new { success = true, message = "Deleted successfully." });
        }
        catch (DbUpdateException)
        {
            return Json(new { success = false, message = "Cannot delete: This department is currently assigned to one or more users." });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = "Error: " + ex.Message });
        }
    }
}