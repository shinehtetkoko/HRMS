using HRMS.Data.Entities;
using HRMS.Interfaces;
using HRMS.Models.Holiday;
using HRMS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HRMS.Controllers
{
    [Authorize(Roles = "HR")]
    public class HolidayController : Controller
    {
        private readonly ICompanyService _companyService;

        public HolidayController(ICompanyService companyService)
        {
            _companyService = companyService;
        }

        #region HolidaySetup
        /// <summary>
        /// Create holiday from the setup popup.
        /// </summary>
        /// <param name="mdel">The view model containing the holiday model to be saved.</param>
        /// <returns>Redirects to Holiday Setup dashboard with msg.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateHoliday(HolidayViewModel model)
        {
            if (!ModelState.IsValid) return RedirectToAction(nameof(HolidaySetup));

            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;

            if (userId == 0)
            {
                TempData["ErrorMessage"] = "User session is invalid or Account ID not found.";
                return RedirectToAction(nameof(HolidaySetup));
            }

            string errorMessage;
            if (model.Holiday_Id == 0)
            {
                errorMessage = await _companyService.ConfigurePublicHolidaysAsync(model, userId);
            }
            else
            {
                errorMessage = await _companyService.UpdatePublicHolidaysAsync(model, userId);
            }

            if (string.IsNullOrEmpty(errorMessage))
            {
                TempData["SuccessMessage"] = "Holiday saved successfully!";
                model.Holidays = await _companyService.GetAllPublicHolidaysAsync();
                return RedirectToAction(nameof(HolidaySetup));
            }
            else if (errorMessage == "NoChanges")
            {
                TempData["InfoMessage"] = "No changes were detected.";
            }
            else
            {
                TempData["ErrorMessage"] = "Holiday could not be saved: " + errorMessage;
            }

            model.Holidays = await _companyService.GetAllPublicHolidaysAsync();
            return View(nameof(HolidaySetup), model);
        }

        /// <summary>
        /// Retrieves details for a specific public holiday.
        /// </summary>
        /// <param name="id">The unique identifier of the public holiday targeted for modification.</param>
        /// <returns>A view displaying the filled holiday data profile structure, or a redirect action if the holiday asset record is missing.</returns>
        [HttpGet]
        public async Task<IActionResult> EditHoliday(int id)
        {
            var holidays = await _companyService.GetAllPublicHolidaysAsync();
            var holidayToEdit = holidays.FirstOrDefault(h => h.Holiday_Id == id);

            if (holidayToEdit == null) return RedirectToAction(nameof(HolidaySetup));
            var model = new HolidayViewModel
            {
                Holiday_Id = holidayToEdit.Holiday_Id,
                Holiday_Name = holidayToEdit.Holiday_Name,
                Holiday_Type = holidayToEdit.Holiday_Type,
                Start_Date = holidayToEdit.Start_Date,
                End_Date = holidayToEdit.End_Date,
                Is_Recurring = holidayToEdit.Is_Recurring ?? false,
                Holidays = holidays
            };

            return View("HolidaySetup", model);
        }

        /// <summary>
        /// Handles requests to safely remove a holiday record asset permanently from system state and tracks contextual workflow result messages.
        /// </summary>
        /// <param name="id">The unique identifier of the target public holiday marked for deletion.</param>
        /// <returns>Redirects back to the holiday setup dashboard.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteHoliday(int id)
        {
            var result = await _companyService.DeletePublicHolidayAsync(id);
            TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                ? "Holiday deleted successfully!"
                : "Failed to delete holiday.";

            return RedirectToAction(nameof(HolidaySetup));
        }

        /// <summary>
        /// Fetch all holidays and display the Holiday Setup dashboard.
        /// </summary>
        /// <returns>The view for the Holiday Setup dashboard.</returns>
        [HttpGet]
        [Route("HolidaySetup")]
        [Route("Holiday/HolidaySetup")]
        public async Task<IActionResult> HolidaySetup()
        {
            var holidays = await _companyService.GetAllPublicHolidaysAsync();

            var model= new HolidayViewModel
            {
                Holidays = holidays
            };
            return View(model);
        }
        #endregion


    }
}
