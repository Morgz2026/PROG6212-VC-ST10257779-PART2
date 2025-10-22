using System.ComponentModel.DataAnnotations;

namespace PROG6212_VC_ST10257779.ViewModels
{
    public class ClaimForm
    {
        [Required, Display(Name = "Lecturer Name")]
        [StringLength(80, MinimumLength = 3)]
        public string LecturerName { get; set; } = string.Empty;

        [Range(2020, 2100)]
        public int Year { get; set; }

        [Range(1, 12)]
        public int Month { get; set; }

        [Range(0.5, 300), Display(Name = "Hours Worked")]
        public decimal HoursWorked { get; set; }

        [Range(50, 2000), Display(Name = "Hourly Rate (R)")]
        public decimal HourlyRate { get; set; }
    }
}
