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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateHoliday(HolidayViewModel model)
        {
            if (!ModelState.IsValid) return RedirectToAction(nameof(HolidaySetup));

            var accountIdClaim = User.FindFirst("AccountId")?.Value;
            int userId = int.TryParse(accountIdClaim, out int id) ? id : 0;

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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteHoliday(int id)
        {
            var accountIdClaim = User.FindFirst("AccountId")?.Value;
            int userId = int.TryParse(accountIdClaim, out var uId) ? uId : 0;

            var result = await _companyService.DeletePublicHolidayAsync(id, userId);
            TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                ? "Holiday deleted successfully!"
                : "Failed to delete holiday.";

            return RedirectToAction(nameof(HolidaySetup));
        }

        [HttpGet]
        [Route("HolidaySetup")]
        [Route("Holiday/HolidaySetup")]
        public async Task<IActionResult> HolidaySetup()
        {
            var holidays = await _companyService.GetAllPublicHolidaysAsync();

            var model = new HolidayViewModel
            {
                Holidays = holidays
            };
            return View(model);
        }

        #endregion

    }
}
