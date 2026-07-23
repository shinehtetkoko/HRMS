using HRMS.Data;
using HRMS.Data.Entities;
using HRMS.Interfaces;
using HRMS.Models.Admin;
using HRMS.Models.Holiday;
using Microsoft.EntityFrameworkCore;
using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace HRMS.Services
{
    public class CompanyService : ICompanyService
    {
        private readonly AppDbContext _context;
        private readonly IAuditLogService _auditLogService;

        public CompanyService(AppDbContext context, IAuditLogService auditLogService)
        {
            _context = context;
            _auditLogService = auditLogService;
        }

        #region Company Profile Operations
        /// <summary>
        /// Fetches the company profile record from the database and maps it to a ViewModel.
        /// </summary>
        /// <returns>The CompanyProfileViewModel containing company details, or null if no record exists.</returns>
        public async Task<CompanyProfileViewModel?> GetCompanyProfileAsync()
        {
            var company = await _context.Companies.FirstOrDefaultAsync();
            if (company == null) return null;

            return new CompanyProfileViewModel
            {
                Comp_Id = company.Comp_Id,
                Comp_Name = company.Comp_Name,
                Comp_Ph_No = company.Comp_Ph_No,
                Comp_Email = company.Comp_Email,
                Comp_Location = company.Comp_Location,
                Description = company.Description,
                Office_Start_Time = company.Office_Start_Time,
                Office_End_Time = company.Office_End_Time
            };
        }

        /// <summary>
        /// Updates the existing company profile details with the new data submitted by the admin.
        /// </summary>
        /// <param name="model">The data payload containing the modified company profile details.</param>
        /// <returns>A tuple indicating success status and a feedback message.</returns>
        public async Task<(bool Success, string Message)> UpdateCompanyProfileAsync(CompanyProfileViewModel model, int adminId)
        {
            try
            {
                var existingCompany = await _context.Companies.FirstOrDefaultAsync(c => c.Comp_Id == model.Comp_Id);

                if (existingCompany == null)
                {
                    return (false, "Company profile not found");
                }

                existingCompany.Comp_Ph_No = model.Comp_Ph_No;
                existingCompany.Comp_Email = model.Comp_Email;
                existingCompany.Comp_Location = model.Comp_Location;
                existingCompany.Description = model.Description;

                existingCompany.updated_at = DateTime.UtcNow;

                _context.Companies.Update(existingCompany);
                await _context.SaveChangesAsync();
                await _auditLogService.AddLogAsync(adminId, existingCompany, "Company Profile", "Updated");
                return (true, "Company profile updated successfully!");
            }
            catch (Exception ex)
            {
                return (false, "Internal server error occurred while updating profile.");
            }
        }
        #endregion


        #region HolidaySetup

        public async Task<string> ConfigurePublicHolidaysAsync(HolidayViewModel model, int userId)
        {
            if (string.IsNullOrWhiteSpace(model.Holiday_Name) || !Regex.IsMatch(model.Holiday_Name, @"^[a-zA-Z\s]+$"))
            {
                return "Holiday name cannot contain numbers or special characters.";
            }

            var newStart = model.Start_Date;
            var newEnd = model.End_Date;

            var isInvalid = await _context.PublicHolidays.AnyAsync(h =>
                h.Holiday_Name == model.Holiday_Name ||
                (newStart <= h.End_Date && newEnd >= h.Start_Date));

            if (isInvalid) return "This holiday name or date range is already registered.";

            var holiday = new PublicHoliday
            {
                Holiday_Name = model.Holiday_Name,
                Holiday_Type = model.Holiday_Type,
                Start_Date = model.Start_Date,
                End_Date = model.End_Date,
                Is_Recurring = model.Is_Recurring,
                Created_At = DateTime.UtcNow,
                Created_By_User_Id = userId
            };

            _context.PublicHolidays.Add(holiday);

            if (holiday.Is_Recurring == true)
            {
                var nextYearHoliday = new PublicHoliday
                {
                    Holiday_Name = holiday.Holiday_Name + " (Recurring)",
                    Holiday_Type = holiday.Holiday_Type,
                    Start_Date = holiday.Start_Date.AddYears(1),
                    End_Date = holiday.End_Date.AddYears(1),
                    Is_Recurring = true,
                    Created_At = DateTime.UtcNow,
                    Created_By_User_Id = holiday.Created_By_User_Id
                };
                _context.PublicHolidays.Add(nextYearHoliday);
            }

            try
            {
                await _context.SaveChangesAsync();

                // Audit Log for Create Holiday
                await _auditLogService.AddLogAsync(userId, holiday, "Holiday Setup", "Created New Holiday");

                return string.Empty;
            }
            catch (Exception)
            {
                return "Database save failed.";
            }
        }

        public async Task<PublicHoliday?> GetHolidayByIdAsync(int id) => await _context.PublicHolidays.FindAsync(id);

        public async Task<string> UpdatePublicHolidaysAsync(HolidayViewModel model, int userId)
        {
            var holiday = await _context.PublicHolidays.FindAsync(model.Holiday_Id);
            if (holiday == null) return "Holiday not found.";

            bool isChanged = holiday.Holiday_Name != model.Holiday_Name ||
                     holiday.Holiday_Type != model.Holiday_Type ||
                     holiday.Start_Date != model.Start_Date ||
                     holiday.End_Date != model.End_Date ||
                     holiday.Is_Recurring != model.Is_Recurring;

            if (!isChanged) return "NoChanges";

            holiday.Holiday_Name = model.Holiday_Name;
            holiday.Holiday_Type = model.Holiday_Type;
            holiday.Start_Date = model.Start_Date;
            holiday.End_Date = model.End_Date;
            holiday.Is_Recurring = model.Is_Recurring;

            try
            {
                await _context.SaveChangesAsync();

                // Audit Log for Update Holiday
                await _auditLogService.AddLogAsync(userId, holiday, "Holiday Setup", "Updated Holiday Details");

                return string.Empty;
            }
            catch (Exception)
            {
                return "Database update failed.";
            }
        }

        public async Task<bool> DeletePublicHolidayAsync(int holidayId, int userId)
        {
            var holiday = await _context.PublicHolidays.FindAsync(holidayId);
            if (holiday == null) return false;

            _context.PublicHolidays.Remove(holiday);

            var success = await _context.SaveChangesAsync() > 0;
            if (success)
            {
                // Audit Log for Delete Holiday
                await _auditLogService.AddLogAsync(userId, holiday, "Holiday Setup", "Deleted Public Holiday");
            }

            return success;
        }

        public async Task<List<PublicHoliday>> GetAllPublicHolidaysAsync()
        {
            return await _context.PublicHolidays
                .Include(t => t.Creator)
                .OrderBy(h => h.Start_Date)
                .ToListAsync();
        }

        #endregion
    }
}