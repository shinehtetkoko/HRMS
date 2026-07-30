using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace HRMS.Models.Attendance
{
    public class DailyCheckInViewModel
    {
        [Required(ErrorMessage = "Work location is required.")]
        public string WorkLocation { get; set; } = string.Empty;

        [Required(ErrorMessage = "Check-in mode is required.")]
        public string CheckInMode { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "Location details must be 50 characters or less.")]
        public string? LocationDetails { get; set; }

        public IFormFile? Attachment { get; set; }
        public string? AttachmentPath { get; set; }
        public bool IsAlreadyCheckedIn { get; set; }
        public bool IsAlreadyCheckedOut { get; set; }
    }
}
