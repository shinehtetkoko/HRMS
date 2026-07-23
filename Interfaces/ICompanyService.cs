using HRMS.Models.Admin;
using HRMS.Data.Entities;
using HRMS.Models.Holiday;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace HRMS.Interfaces
{
    public interface ICompanyService
    {
        Task<CompanyProfileViewModel?> GetCompanyProfileAsync();
        Task<(bool Success, string Message)> UpdateCompanyProfileAsync(CompanyProfileViewModel model, int adminId);

        Task<string> ConfigurePublicHolidaysAsync(HolidayViewModel model, int userId);
        Task<PublicHoliday?> GetHolidayByIdAsync(int id);
        Task<string> UpdatePublicHolidaysAsync(HolidayViewModel model, int userId);
        Task<bool> DeletePublicHolidayAsync(int holidayId, int userId);
        Task<List<PublicHoliday>> GetAllPublicHolidaysAsync();
    }
}