using HRMS.Models;

namespace HRMS.Interfaces
{
    public interface ITeamService
    {
        Task<MyTeamViewModel> GetMyTeamDashboardAsync(string status, string? selectedEmployeeId, int page);
    }
}
